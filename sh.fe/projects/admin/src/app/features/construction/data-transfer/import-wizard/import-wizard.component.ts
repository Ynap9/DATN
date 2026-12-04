import { Component, DestroyRef, effect, inject, input, output, untracked, viewChild } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { filter, finalize, merge, Subscription, switchMap } from 'rxjs';
import { IPairImportProgress, PairImportStore } from '@/core/realtime/pair-import.store';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { ISheetHeader } from '@/models/document-field.model';
import { IViewProjectPair } from '@/models/project.model';
import {
    IImportExcelOverwriteSubmission,
    IImportExcelSubmission,
    IImportOverwriteSubmission,
    IImportSheetSubmission,
    IImportSubmission,
    IUploadImportExcelResult,
} from '@/models/submission.model';
import { ProjectService } from '@/services/project.service';
import { SharedService } from '@/services/shared.service';
import { SubmissionService } from '@/services/submission.service';
import { BaseComponent } from '@/shared/base/base.component';
import { BACKGROUND_TASK_STATUS } from '@/shared/constants/background-task.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { PROJECT_URL } from '@/shared/constants/project.constants';
import { REALTIME_EVENT, REALTIME_STATUS } from '@/shared/constants/realtime.constants';
import { BACKGROUND_JOB_STATUS, IMPORT_KIND, IMPORT_SOURCE, ImportKind, ImportSource, SUBMISSION_ERROR_CODE } from '@/shared/constants/submission.constants';
import { SharedImports } from '@/shared/import.shared';
import { IBaseResponse } from '@/shared/models/request-paging.base.models';
import { pollWhileDisconnected } from '@/shared/utils/realtime-poll';
import { newRequestId } from '@/shared/utils/request-id';
import {
    createColumnMapping,
    getVerifyView,
    IImportColumnMapping,
    IImportFieldRow,
    IMPORT_DEFAULT_START_COLUMN,
    IMPORT_FIXED_COLUMN_KEYS,
    IMPORT_KIND_OPTIONS,
    IMPORT_STEPS,
    isColumnMappingComplete,
    IVerifyImportResult,
    TOAST_ERROR_CODES,
    toHeaderKey,
} from '../data-transfer.constants';
import { ImportFieldStepComponent } from '../import-field-step/import-field-step.component';
import { ImportKindStepComponent } from '../import-kind-step/import-kind-step.component';
import { ImportRunningStepComponent } from '../import-running-step/import-running-step.component';
import { ImportSourceStepComponent } from '../import-source-step/import-source-step.component';
import { ImportVerifyStepComponent } from '../import-verify-step/import-verify-step.component';

const STEP = {
    SOURCE: 0,
    FIELD: 1,
    KIND: 2,
    VERIFY: 3,
} as const;

// Wizard import 4 bước của tab Nhập (48.5); đổi cặp → về bước 1, bỏ file đã tải (48.4). Import chạy nền theo tác vụ: cặp đang import
// (của mình hay người khác, kể cả rời màn vào lại) thì mở thẳng bước 4 ở trạng thái đang chạy
@Component({
    selector: 'app-import-wizard',
    imports: [SharedImports, ImportSourceStepComponent, ImportFieldStepComponent, ImportKindStepComponent, ImportVerifyStepComponent, ImportRunningStepComponent],
    templateUrl: './import-wizard.component.html',
})
export class ImportWizardComponent extends BaseComponent {
    private readonly _projectService = inject(ProjectService);
    private readonly _submissionService = inject(SubmissionService);
    private readonly _pairImportStore = inject(PairImportStore);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _destroyRef = inject(DestroyRef);

    pair = input.required<IViewProjectPair>();
    // Import xong: màn cha tải lại số văn bản (48.14)
    imported = output<void>();
    // 337: không còn quản lý dự án, màn cha tải lại danh sách cặp (48.18)
    forbidden = output<void>();
    private readonly _sourceStep = viewChild(ImportSourceStepComponent);
    private readonly _fieldStep = viewChild(ImportFieldStepComponent);

    readonly stepKey = STEP;
    readonly steps = IMPORT_STEPS;
    readonly canViewTasks = inject(SharedService).isGranted(PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW);

    step: number = STEP.SOURCE;
    source: ImportSource = IMPORT_SOURCE.SHEET;
    kind: ImportKind = IMPORT_KIND.APPEND;
    upload: IUploadImportExcelResult | null = null;
    sheetName: string | null = null;
    // Bước 1 nguồn Google: link người dùng dán, danh sách sheet đã lấy, sheet đã chọn; cột bắt đầu đọc dùng cho cả Google và Excel
    url = '';
    googleSheets: ISheetHeader[] = [];
    googleSheet: string | null = null;
    startColumn = IMPORT_DEFAULT_START_COLUMN;
    // Bước 2 ghép trường: null = chưa tải từ BE; xoá khi bước 1 đổi để bước 2 gọi match lại (63.10)
    fieldRows: IImportFieldRow[] | null = null;
    fieldError: string | null = null;
    isSavingFields = false;
    private _sourceSignature = '';
    mapping: IImportColumnMapping = createColumnMapping();
    // Tên sheet Google gắn với dự án chỉ có ở chi tiết dự án, không có trong cặp
    googleSheetName: string | null = null;

    verifyResult: IVerifyImportResult | null = null;
    // Lỗi chạy thử hiện dưới lưới cột ở bước 3, lỗi import hiện ở bước 4
    verifyError: string | null = null;
    importError: string | null = null;
    isVerifying = false;
    // Đang gửi yêu cầu tạo tác vụ import
    isStarting = false;
    // Tác vụ import đang chạy của cặp; ownTaskId = tác vụ wizard này tạo, chỉ tác vụ của mình mới hiện tóm tắt lựa chọn và kết quả
    running: IPairImportProgress | null = null;
    progressText: string | null = null;
    ownTaskId: number | null = null;
    // Khác null = import xong, thay nội dung wizard bằng khối Xong
    doneMessage: string | null = null;
    // Sinh một lần mỗi lần bấm Import, bấm lại sau lỗi mạng dùng lại để BE không tạo tác vụ thứ hai
    private _requestId: string | null = null;
    private _requestSubscription: Subscription | null = null;

    get verifyView() {
        return this.verifyResult ? getVerifyView(this.kind, this.verifyResult, !!this.appendPageCountColumn) : null;
    }

    get isBusy() {
        return this.isVerifying || this.isStarting || this.isSavingFields || !!this.running;
    }

    // Nguồn · kiểu · các cột đã chọn
    // Cột Số trang chỉ thuộc kiểu Thêm mới; kiểu khác gửi '' (48.15)
    private get appendPageCountColumn() {
        return this.kind === IMPORT_KIND.APPEND ? this.mapping.pageCountColumn.trim() : '';
    }

    // Nguồn · kiểu · số trường đã ghép · các cột cố định đã chọn (63.8)
    get summaryChips() {
        const columns = [this.mapping.fileColumnImport, this.mapping.profileRange, this.mapping.box, this.appendPageCountColumn].map((column) => column.trim()).filter(Boolean);
        const sourceChip = this.source === IMPORT_SOURCE.SHEET ? `Google Sheet · ${this.googleSheet}` : `Excel · ${this.upload?.fileName} · ${this.sheetName}`;
        return [sourceChip, this.getStepSummary(STEP.KIND), `Đã ghép ${this.fieldRows?.length ?? 0} trường`, columns.join(' · ')];
    }

    get primaryLabel() {
        if (this.step === STEP.FIELD && this.isSavingFields) return 'Đang lưu…';
        if (this.step === STEP.KIND) return this.isVerifying ? 'Đang chạy thử…' : 'Chạy thử';
        if (this.step !== STEP.VERIFY) return 'Tiếp tục';
        if (this.running) return 'Đang chạy…';
        if (this.importError) return this.isVerifying ? 'Đang chạy thử…' : 'Thử lại';
        return this.verifyView?.actionLabel ?? '';
    }

    get canPrimary() {
        if (this.isBusy) return false;
        switch (this.step) {
            case STEP.SOURCE:
                return this.source === IMPORT_SOURCE.SHEET ? !!this.googleSheet : !!this.upload && !!this.sheetName;
            case STEP.FIELD:
                return !!this._fieldStep() && !this._fieldStep()!.isBlocked;
            case STEP.KIND:
                return isColumnMappingComplete(this.mapping, this.kind);
            default:
                return !!this.importError || !!this.verifyView?.main.value;
        }
    }

    // Header của sheet đang chọn ở bước 1, làm gợi ý ở bước Ghép cột
    get sheetHeaders() {
        const isGoogle = this.source === IMPORT_SOURCE.SHEET;
        const sheets = isGoogle ? this.googleSheets : (this.upload?.sheets ?? []);
        return sheets.find((sheet) => sheet.sheetName === (isGoogle ? this.googleSheet : this.sheetName))?.headers ?? [];
    }

    constructor() {
        super();
        effect(() => {
            const pair = this.pair();
            untracked(() => this.reset(pair));
        });
        toObservable(this.pair)
            .pipe(
                switchMap((pair) => this._pairImportStore.watch(pair.projectId, pair.documentTypeId)),
                takeUntilDestroyed(),
            )
            .subscribe((running) => this.onPairImport(running));
        this._realtimeService
            .on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED)
            .pipe(takeUntilDestroyed())
            .subscribe((event) => this.onTaskUpdated(event));
        // Tin phát lúc mất kết nối không tới: nối lại thì hỏi lại tác vụ của mình, còn mất kết nối thì hỏi định kỳ
        const status$ = toObservable(this._realtimeService.status);
        merge(status$.pipe(filter((status, index) => index > 0 && status === REALTIME_STATUS.CONNECTED)), pollWhileDisconnected(status$))
            .pipe(takeUntilDestroyed())
            .subscribe(() => this.checkOwnTask());
    }

    // Tác vụ đang chạy không do wizard này tạo: lựa chọn trên wizard không phải của tác vụ đó
    get isForeignRunning() {
        return !!this.running && this.running.taskId !== this.ownTaskId;
    }

    // Dòng xám dưới tên bước: lựa chọn đã chọn, chỉ hiện từ bước đang đứng trở về trước
    getStepSummary(index: number) {
        if (index > this.step || this.isForeignRunning) return '';
        if (index === STEP.SOURCE) {
            const sheetName = this.source === IMPORT_SOURCE.SHEET ? this.googleSheet : this.sheetName;
            if (!sheetName) return '';
            return this.source === IMPORT_SOURCE.SHEET ? `${sheetName} · Google Sheet` : `${this.upload?.fileName} · ${sheetName}`;
        }
        if (index === STEP.FIELD) return this.fieldRows ? `Đã ghép ${this.fieldRows.filter((row) => row.columnIndex !== null).length} / ${this.fieldRows.length} trường` : '';
        if (index === STEP.KIND) return IMPORT_KIND_OPTIONS.find((option) => option.value === this.kind)?.label ?? '';
        return '';
    }

    onPrimary() {
        if (!this.canPrimary) return;
        if (this.step === STEP.KIND || (this.step === STEP.VERIFY && this.importError)) {
            this.verify();
        } else if (this.step === STEP.VERIFY) {
            this.runImport();
        } else if (this.step === STEP.FIELD) {
            if (this._fieldStep()!.validateRequired()) this.saveFieldMapping();
        } else {
            if (this.step === STEP.SOURCE) this.resetWhenSourceChanged();
            this.step++;
        }
    }

    // Rời bước 4 là bỏ kết quả chạy thử: sang lại bước 4 luôn phải chạy thử (48.12)
    back() {
        if (this.step === STEP.VERIFY) this.clearVerify();
        this.step--;
    }

    // Về bước 1, giữ link + sheet / file Excel đã tải; ghép đọc lại từ BE khi sang bước 2 (63.11)
    importMore() {
        this.doneMessage = null;
        this.clearVerify();
        this.fieldRows = null;
        this.fieldError = null;
        this.step = STEP.SOURCE;
    }

    // 211 / 337 khi tải ghép: toast (337 kèm tải lại danh sách cặp) (63.13)
    onFieldToastFailed(res: IBaseResponse) {
        this.toBoxError(res);
    }

    openSubmissionList() {
        this.router.navigate([PROJECT_URL, this.pair().projectId, 'metadata', this.pair().documentTypeId]);
    }

    // Bước 1 đổi link / sheet / file / cột bắt đầu thì ghép cũ không còn đúng: bước 2 tải lại từ BE, ô cột cố định không còn trong header mới bị xoá (63.10)
    private resetWhenSourceChanged() {
        const signature = [this.source, this.url.trim(), this.googleSheet, this.upload?.fileKey, this.sheetName, this.startColumn].join('|');
        if (signature === this._sourceSignature) return;
        this._sourceSignature = signature;
        this.fieldRows = null;
        this.fieldError = null;
        this.clearMissingFixedColumns();
    }

    private clearMissingFixedColumns() {
        const headerKeys = new Set(this.sheetHeaders.slice(this.startColumn - 1).map(toHeaderKey));
        const mapping = { ...this.mapping };
        for (const key of IMPORT_FIXED_COLUMN_KEYS) {
            if (mapping[key] && !headerKeys.has(toHeaderKey(mapping[key]))) mapping[key] = '';
        }
        this.mapping = mapping;
    }

    // Luôn lưu đủ mọi trường (63.5); BE bỏ qua khi không đổi. Lỗi → khung đỏ dưới bảng, ở lại bước
    private saveFieldMapping() {
        const headers = this.sheetHeaders;
        this.isSavingFields = true;
        this.fieldError = null;
        this._requestSubscription = this._submissionService
            .saveImportFieldMapping({
                projectId: this.pair().projectId,
                documentTypeId: this.pair().documentTypeId,
                headers,
                startColumn: this.startColumn,
                fields: this.fieldRows!.map((row) => ({ documentFieldId: row.documentFieldId, fieldImport: headers[row.columnIndex!], columnIndex: row.columnIndex! })),
            })
            .pipe(
                finalize(() => (this.isSavingFields = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) {
                    this.step++;
                    return;
                }
                this.fieldError = this.toBoxError(res);
            });
    }

    // Lỗi chạy thử (kể cả bấm Thử lại ở bước 4) → về bước 3, khung đỏ câu BE trả (48.11)
    private verify() {
        const request =
            this.source === IMPORT_SOURCE.SHEET
                ? this._submissionService.verifyImport(this.kind, this.buildSheetBody())
                : this._submissionService.verifyImportExcel(this.kind, this.buildExcelBody());
        this.isVerifying = true;
        this._requestSubscription = request
            .pipe(
                finalize(() => (this.isVerifying = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) {
                    this.clearVerify();
                    this.verifyResult = res.data;
                    this.step = STEP.VERIFY;
                    return;
                }
                const error = this.toBoxError(res);
                if (!error) return;
                this.clearVerify();
                this.verifyError = error;
                this.step = STEP.KIND;
            });
    }

    // Google và Excel đều tạo tác vụ nền rồi theo dõi theo taskId; 212 (cặp đang có tác vụ) hiện câu BE ở khung đỏ như lỗi khác
    private runImport() {
        this._requestId ??= newRequestId();
        const requestId = this._requestId;
        const request =
            this.source === IMPORT_SOURCE.SHEET
                ? this._submissionService.createImportJob(this.kind, { ...this.buildSheetBody(), requestId })
                : this._submissionService.createImportExcelJob(this.kind, { ...this.buildExcelBody(), requestId });
        this.importError = null;
        this.isStarting = true;
        this._requestSubscription = request
            .pipe(
                finalize(() => (this.isStarting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                this._requestId = null;
                if (!this.isResponseSucceed(res, false)) {
                    this.importError = this.toBoxError(res);
                    return;
                }
                this.ownTaskId = Number(res.data.jobId);
                if (this.running?.taskId !== this.ownTaskId) this.running = { taskId: this.ownTaskId, progress: 0 };
                // Tác vụ nhỏ có thể xong trước khi nhận được id: hỏi trạng thái một lần
                this.checkOwnTask();
            });
    }

    // Cặp bắt đầu / thôi import; tác vụ của mình thôi chạy thì chờ BackgroundTaskUpdated / GET job báo kết quả
    private onPairImport(running: IPairImportProgress | null) {
        if (running) {
            if (running.taskId !== this.running?.taskId) {
                this.progressText = null;
                if (running.taskId !== this.ownTaskId) this.showForeignRunning();
            }
            this.running = running;
        } else if (this.running && this.running.taskId !== this.ownTaskId) {
            // Tác vụ không do wizard này tạo đã xong: dữ liệu đã đổi nên làm lại từ bước 1
            this.running = null;
            this.progressText = null;
            this.importMore();
        }
    }

    private onTaskUpdated(event: IBackgroundTaskUpdatedEvent) {
        if (event.id !== this.running?.taskId) return;
        this.progressText = event.progressText;
        if (event.id === this.ownTaskId && (event.status === BACKGROUND_TASK_STATUS.SUCCEEDED || event.status === BACKGROUND_TASK_STATUS.FAILED)) this.checkOwnTask();
    }

    // Lấy kết quả tác vụ của mình (câu kết quả / câu lỗi); còn chạy thì thôi
    private checkOwnTask() {
        const taskId = this.ownTaskId;
        if (taskId === null) return;
        this._submissionService
            .findImportJob(String(taskId))
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (taskId !== this.ownTaskId) return;
                const isSucceed = this.isResponseSucceed(res, false);
                if (isSucceed && res.data.status !== BACKGROUND_JOB_STATUS.DONE && res.data.status !== BACKGROUND_JOB_STATUS.FAILED) return;
                this.ownTaskId = null;
                this.running = null;
                this.progressText = null;
                if (!isSucceed) {
                    this.importError = this.toBoxError(res);
                } else if (res.data.status === BACKGROUND_JOB_STATUS.DONE) {
                    this.finish(res.data.resultMessage ?? '');
                } else {
                    this.importError = res.data.errorMessage;
                }
            });
    }

    // Người khác (hoặc chính mình trước khi rời màn) đang import cặp này: bỏ lựa chọn dở, hiện bước 4 đang chạy
    private showForeignRunning() {
        this._requestSubscription?.unsubscribe();
        this.isVerifying = false;
        this.isSavingFields = false;
        this.clearVerify();
        this.doneMessage = null;
        this.step = STEP.VERIFY;
    }

    // 211 / 337 báo bằng toast (337 kèm tải lại danh sách cặp) và trả null; lỗi khác trả câu BE để hiện khung đỏ (48.18)
    private toBoxError(res: IBaseResponse) {
        if (!TOAST_ERROR_CODES.includes(res.code)) return res.message;
        this.messageError(res.message);
        if (res.code === SUBMISSION_ERROR_CODE.PROJECT_NOT_MANAGED) this.forbidden.emit();
        return null;
    }

    private finish(message: string) {
        this.doneMessage = message;
        this.imported.emit();
    }

    private clearVerify() {
        this.verifyResult = null;
        this.verifyError = null;
        this.importError = null;
        this._requestId = null;
    }

    // Body chung (48.15): ô trống gửi ''; ghi đè không dùng cột link
    private buildBaseBody(): IImportSubmission {
        return {
            projectId: this.pair().projectId,
            documentTypeId: this.pair().documentTypeId,
            fileColumnImport: this.mapping.fileColumnImport.trim(),
            linkColumnImport: this.kind === IMPORT_KIND.OVERWRITE ? '' : this.mapping.linkColumnImport.trim(),
            profileRange: this.mapping.profileRange.trim(),
            box: this.mapping.box.trim(),
            pageCountColumn: this.appendPageCountColumn,
            startColumn: this.startColumn,
        };
    }

    private buildOverwriteFields() {
        return {
            columnImport: this.mapping.columnImport.trim(),
            documentFieldId: this.mapping.documentFieldId!,
            overwriteChecked: this.mapping.overwriteChecked,
        };
    }

    // Cả 3 kiểu đọc link + sheet người dùng chọn ở bước 1 (63.9)
    private buildSheetBody(): IImportSheetSubmission | IImportOverwriteSubmission {
        const body: IImportSheetSubmission = { ...this.buildBaseBody(), url: this.url.trim(), sheetName: this.googleSheet! };
        return this.kind === IMPORT_KIND.OVERWRITE ? { ...body, ...this.buildOverwriteFields() } : body;
    }

    // Excel ghi đè không có url
    private buildExcelBody(): IImportExcelSubmission | IImportExcelOverwriteSubmission {
        const body: IImportExcelSubmission = { ...this.buildBaseBody(), fileKey: this.upload!.fileKey, sheetName: this.sheetName! };
        return this.kind === IMPORT_KIND.OVERWRITE ? { ...body, ...this.buildOverwriteFields() } : body;
    }

    // Mặc định nguồn Google, link điền sẵn theo dự án; bỏ lượt tải file / chạy thử của cặp cũ. Tác vụ import của cặp cũ vẫn chạy ở BE,
    // chọn lại cặp đó thì PairImportStore báo lại
    private reset(pair: IViewProjectPair) {
        this._sourceStep()?.changeFile();
        this._requestSubscription?.unsubscribe();
        this.isVerifying = false;
        this.isStarting = false;
        this.running = null;
        this.progressText = null;
        this.ownTaskId = null;
        this.clearVerify();
        this.doneMessage = null;
        this.step = STEP.SOURCE;
        this.source = IMPORT_SOURCE.SHEET;
        this.kind = IMPORT_KIND.APPEND;
        this.upload = null;
        this.sheetName = null;
        this.url = pair.urlGoogleSheetSync ?? '';
        this.googleSheets = [];
        this.googleSheet = null;
        this.startColumn = IMPORT_DEFAULT_START_COLUMN;
        this.fieldRows = null;
        this.fieldError = null;
        this.isSavingFields = false;
        this._sourceSignature = '';
        this.mapping = createColumnMapping();
        this.googleSheetName = null;
        if (pair.urlGoogleSheetSync) this.loadGoogleSheetName(pair);
    }

    // Đổi cặp nhanh thì bỏ kết quả của cặp cũ về sau
    private loadGoogleSheetName(pair: IViewProjectPair) {
        this._projectService
            .findById(pair.projectId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (pair !== this.pair() || !this.isResponseSucceed(res, false)) return;
                this.googleSheetName = res.data.googleSheetName;
            });
    }
}
