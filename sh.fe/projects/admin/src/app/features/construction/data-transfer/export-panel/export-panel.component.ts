import { Component, computed, DestroyRef, effect, inject, input, output, untracked } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CheckboxModule } from 'primeng/checkbox';
import { debounceTime, distinctUntilChanged, filter, finalize, map, merge, Observable, pairwise, Subscription, switchMap } from 'rxjs';
import { ShInputNumberComponent, ShSelectComponent } from '@sh/ui';
import { PairImportStore } from '@/core/realtime/pair-import.store';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { IViewProjectPair } from '@/models/project.model';
import { IExportSubmission, ISubmissionExportJob, ISubmissionExportSheetJob, ISubmissionFilter } from '@/models/submission.model';
import { SharedService } from '@/services/shared.service';
import { SubmissionService } from '@/services/submission.service';
import { BaseComponent } from '@/shared/base/base.component';
import { BACKGROUND_TASK_STATUS, BACKGROUND_TASK_URL } from '@/shared/constants/background-task.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { REALTIME_EVENT, REALTIME_STATUS } from '@/shared/constants/realtime.constants';
import {
    BACKGROUND_JOB_STATUS,
    EXPORT_COLUMN_GROUP,
    EXPORT_COLUMNS,
    EXPORT_DOWNLOAD_URL_MS,
    SUBMISSION_CHECK_STATUSES,
    SUBMISSION_ERROR_CODE,
    SUBMISSION_QA_STATUSES,
} from '@/shared/constants/submission.constants';
import { SharedImports } from '@/shared/import.shared';
import { IBaseResponse, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { pollWhileDisconnected } from '@/shared/utils/realtime-poll';
import { newRequestId } from '@/shared/utils/request-id';
import { EXPORT_DEFAULT_COLUMNS, EXPORT_TARGET, EXPORT_TARGET_OPTIONS, ExportTarget, formatNumber, IExportJobRow, TOAST_ERROR_CODES } from '../data-transfer.constants';

const SEARCH_DEBOUNCE_MS = 400;

// Tab Xuất dữ liệu: chọn đích (Excel / Google Sheet), lọc văn bản + chọn cột thêm, tạo tác vụ xuất chạy nền và theo dõi bằng
// BackgroundTaskUpdated tới khi xong (48.16, 48.17, 56); không khoá khi cặp đang import vì xuất chỉ đọc dữ liệu
@Component({
    selector: 'app-export-panel',
    imports: [SharedImports, RouterLink, CheckboxModule, ShSelectComponent, ShInputNumberComponent],
    templateUrl: './export-panel.component.html',
})
export class ExportPanelComponent extends BaseComponent {
    private readonly _submissionService = inject(SubmissionService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _pairImportStore = inject(PairImportStore);
    private readonly _destroyRef = inject(DestroyRef);

    pair = input.required<IViewProjectPair>();
    // 337: không còn quản lý dự án, màn cha tải lại danh sách cặp (48.18)
    forbidden = output<void>();

    readonly jobStatus = BACKGROUND_JOB_STATUS;
    readonly checkStatusOptions = SUBMISSION_CHECK_STATUSES;
    readonly qaStatusOptions = SUBMISSION_QA_STATUSES;
    readonly targetOptions = EXPORT_TARGET_OPTIONS;
    readonly targetKey = EXPORT_TARGET;
    readonly formatNumber = formatNumber;
    readonly keyword = new FormControl('', { nonNullable: true });
    readonly taskListUrl = BACKGROUND_TASK_URL;
    readonly canViewTasks = inject(SharedService).isGranted(PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW);

    target: ExportTarget = EXPORT_TARGET.EXCEL;
    // Đích Google Sheet (56.3): link do người dùng dán, tên sheet chọn từ danh sách BE trả
    sheetUrl = '';
    sheetNames: string[] = [];
    sheetName: string | null = null;
    startRow: number | null = 1;
    isLoadingSheetNames = false;
    statusCheck: number | null = null;
    statusQa: number | null = null;
    selectedColumns = new Set(EXPORT_DEFAULT_COLUMNS);
    // Kèm bảng gộp theo hồ sơ (Task 76): áp cho cả hai đích, giữ khi đổi đích, mặc định tắt
    includeProfileSummary = false;
    // null = đang đếm
    total: number | null = null;
    isCreating = false;
    // Lỗi tạo tác vụ (212 đang có xuất cùng cặp / cùng tab…) hiện dưới nút Xuất
    createError: string | null = null;
    jobs: IExportJobRow[] = [];
    // Sinh một lần mỗi lần bấm Xuất, bấm lại sau lỗi mạng dùng lại để BE không tạo tác vụ thứ hai
    private _requestId: string | null = null;
    private _countSubscription: Subscription | null = null;
    private _sheetNamesSubscription: Subscription | null = null;
    // Đổi cặp dự án / loại (tải lại cùng cặp thì không đổi) mới làm lại khối đích Sheet (56.6)
    private readonly _pairKey = computed(() => `${this.pair().projectId}-${this.pair().documentTypeId}`);

    // Nhóm hộp tick theo thứ tự EXPORT_COLUMN_GROUP; dự án không QA thì ẩn cả nhóm QA
    get columnGroups() {
        return Object.values(EXPORT_COLUMN_GROUP)
            .filter((group) => group !== EXPORT_COLUMN_GROUP.QA || this.pair().isQaEnabled)
            .map((group) => ({ name: group, columns: EXPORT_COLUMNS.filter((column) => column.group === group) }));
    }

    // Cột thêm gửi lên: chỉ cột đang hiện và đang tick
    get activeColumns() {
        return this.columnGroups.flatMap((group) => group.columns.map((column) => column.value)).filter((value) => this.selectedColumns.has(value));
    }

    get isAllSelected() {
        return this.columnGroups.every((group) => group.columns.every((column) => this.selectedColumns.has(column.value)));
    }

    // Khoá nút Xuất Google Sheet (56.8); còn dòng "Đang ghi…" cùng link + tên sheet thì khoá để không có hai job cùng ghi một tab
    get isSheetExportDisabled() {
        const url = this.sheetUrl.trim();
        const isWriting = this.jobs.some(
            (job) => job.target === EXPORT_TARGET.SHEET && job.status < BACKGROUND_JOB_STATUS.DONE && job.sheetUrl === url && job.sheetName === this.sheetName,
        );
        return !this.total || this.isCreating || !url || !this.sheetName || !this.startRow || this.startRow < 1 || isWriting;
    }

    constructor() {
        super();
        effect(() => {
            this._pairKey();
            untracked(() => this.resetSheetTarget());
        });
        effect(() => {
            const pair = this.pair();
            untracked(() => {
                if (!pair.isQaEnabled) this.statusQa = null;
                this.loadCount();
            });
        });
        this.keyword.valueChanges.pipe(debounceTime(SEARCH_DEBOUNCE_MS), takeUntilDestroyed(this._destroyRef)).subscribe(() => this.loadCount());
        // Import (của mình hay người khác) xong thì số Sẽ xuất cũ, đếm lại; đổi cặp thì thôi theo dõi cặp cũ (cùng cặp mà object mới thì không theo dõi lại kẻo mất lượt đang import → xong)
        toObservable(this.pair)
            .pipe(
                distinctUntilChanged((previous, current) => previous.projectId === current.projectId && previous.documentTypeId === current.documentTypeId),
                switchMap((pair) =>
                    this._pairImportStore.watch(pair.projectId, pair.documentTypeId).pipe(
                        map((running) => !!running),
                        distinctUntilChanged(),
                        pairwise(),
                        filter(([wasRunning, isRunning]) => wasRunning && !isRunning),
                    ),
                ),
                takeUntilDestroyed(),
            )
            .subscribe(() => this.loadCount());
        this._realtimeService
            .on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED)
            .pipe(
                filter((event) => event.status === BACKGROUND_TASK_STATUS.SUCCEEDED || event.status === BACKGROUND_TASK_STATUS.FAILED),
                takeUntilDestroyed(),
            )
            .subscribe((event) => {
                const row = this.jobs.find((job) => job.jobId === String(event.id) && job.status < BACKGROUND_JOB_STATUS.DONE);
                if (row) this.refreshJob(row);
            });
        // Tin phát lúc mất kết nối không tới: nối lại thì hỏi lại mọi dòng chưa xong, còn mất kết nối thì hỏi định kỳ
        const status$ = toObservable(this._realtimeService.status);
        merge(status$.pipe(filter((status, index) => index > 0 && status === REALTIME_STATUS.CONNECTED)), pollWhileDisconnected(status$))
            .pipe(takeUntilDestroyed())
            .subscribe(() => this.jobs.filter((job) => job.status < BACKGROUND_JOB_STATUS.DONE).forEach((job) => this.refreshJob(job)));
    }

    selectTarget(target: ExportTarget) {
        if (target === this.target) return;
        this.target = target;
        this.createError = null;
        this._requestId = null;
    }

    // Sửa link thì danh sách sheet và tên sheet không còn đúng, phải bấm lấy lại (56.5)
    onSheetUrlChange(url: string) {
        this.sheetUrl = url;
        this.clearSheetNames();
    }

    // Lỗi báo toast; thành công thì chọn sẵn sheet đầu
    loadSheetNames() {
        this._sheetNamesSubscription?.unsubscribe();
        this.isLoadingSheetNames = true;
        this._sheetNamesSubscription = this._submissionService
            .getExportSheetNames({ projectId: this.pair().projectId, documentTypeId: this.pair().documentTypeId, url: this.sheetUrl.trim() })
            .pipe(
                finalize(() => (this.isLoadingSheetNames = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                this.sheetNames = this.isSucceed(res) ? res.data : [];
                this.sheetName = this.sheetNames[0] ?? null;
            });
    }

    // Hỏi xác nhận vì job xoá mọi ô từ dòng bắt đầu trở xuống (56.9)
    exportSheet() {
        const { total, sheetName, startRow } = this;
        if (!total || !sheetName || !startRow) return;
        this._confirmationService.confirm({
            header: 'Xuất ra Google Sheet?',
            message:
                `Ghi ${formatNumber(total)} văn bản vào sheet ${sheetName}, bắt đầu từ dòng ${startRow}. Mọi dữ liệu từ dòng ${startRow} trở xuống của sheet này sẽ bị xoá rồi ghi lại.` +
                `${this.includeProfileSummary ? ' Tab "Gom hồ sơ" của file cũng bị xoá hết rồi ghi lại.' : ''} Không hoàn tác được.`,
            icon: 'pi pi-exclamation-triangle',
            closable: true,
            closeOnEscape: true,
            rejectButtonProps: { label: 'Huỷ', severity: 'secondary', outlined: true },
            acceptButtonProps: { label: 'Xuất' },
            accept: () => this.createSheetJob(total, sheetName, startRow),
        });
    }

    onStatusCheckChange(value: number | null) {
        this.statusCheck = value;
        this.loadCount();
    }

    onStatusQaChange(value: number | null) {
        this.statusQa = value;
        this.loadCount();
    }

    toggleColumn(value: string, checked: boolean) {
        if (checked) {
            this.selectedColumns.add(value);
        } else {
            this.selectedColumns.delete(value);
        }
    }

    toggleAll() {
        const values = this.columnGroups.flatMap((group) => group.columns.map((column) => column.value));
        this.selectedColumns = this.isAllSelected ? new Set() : new Set([...this.selectedColumns, ...values]);
    }

    exportExcel() {
        if (!this.total) return;
        this.createExcelJob({ ...this.buildFilter(), columns: this.activeColumns, includeProfileSummary: this.includeProfileSummary || undefined });
    }

    // File đã bị dọn (352): xuất lại đúng bộ lọc + cột lúc bấm lần trước, thành một dòng mới
    reExport(row: IExportJobRow) {
        if (row.query) this.createExcelJob(row.query);
    }

    // Link quá 15 phút thì hỏi lại job để lấy link mới rồi mới mở
    download(row: IExportJobRow) {
        if (row.downloadUrl && row.readyAt && Date.now() - row.readyAt < EXPORT_DOWNLOAD_URL_MS) {
            window.open(row.downloadUrl, '_blank');
            return;
        }

        this._submissionService
            .findExportJob(row.jobId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                this.applyJob(row, res);
                if (row.downloadUrl) window.open(row.downloadUrl, '_blank');
            });
    }

    private createExcelJob(query: IExportSubmission) {
        this.createJob(this._submissionService.createExportJob({ ...query, requestId: this.useRequestId() }), (job) => ({
            ...job,
            target: EXPORT_TARGET.EXCEL,
            query,
            isExpired: false,
            includeProfileSummary: !!query.includeProfileSummary,
            downloadUrl: null,
            errorMessage: null,
            readyAt: null,
        }));
    }

    // Dòng Sheet ghi lại link và tên sheet đã dùng, số văn bản lúc bấm để hiện trong danh sách "Đã xuất" (56.10, 56.11)
    private createSheetJob(total: number, sheetName: string, startRow: number) {
        const url = this.sheetUrl.trim();
        const query = { ...this.buildFilter(), columns: this.activeColumns, includeProfileSummary: this.includeProfileSummary || undefined, url, sheetName, startRow };
        this.createJob(this._submissionService.createExportSheetJob({ ...query, requestId: this.useRequestId() }), (job) => ({
            jobId: job.jobId,
            target: EXPORT_TARGET.SHEET,
            fileName: '',
            isExpired: false,
            sheetUrl: url,
            sheetName,
            startRow,
            total,
            includeProfileSummary: this.includeProfileSummary,
            status: job.status,
            downloadUrl: null,
            errorMessage: null,
            readyAt: null,
        }));
    }

    // Lỗi tạo tác vụ hiện dưới nút (211 / 337 vẫn toast, 337 báo màn cha); thành công thêm dòng rồi hỏi trạng thái một lần vì tác vụ nhỏ có thể xong trước khi nhận được id
    private createJob<T>(request: Observable<IBaseResponseWithData<T>>, toRow: (job: T) => IExportJobRow) {
        if (this.isCreating) return;
        this.isCreating = true;
        this.createError = null;
        request
            .pipe(
                finalize(() => (this.isCreating = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                this._requestId = null;
                if (!this.isResponseSucceed(res, false)) {
                    if (TOAST_ERROR_CODES.includes(res.code)) {
                        this.isSucceed(res);
                    } else {
                        this.createError = res.message;
                    }
                    return;
                }
                const row = toRow(res.data);
                this.jobs = [row, ...this.jobs];
                this.refreshJob(row);
            });
    }

    private useRequestId() {
        this._requestId ??= newRequestId();
        return this._requestId;
    }

    // Hỏi trạng thái một dòng: lúc vừa tạo, khi BackgroundTaskUpdated báo xong / lỗi, khi nối lại và định kỳ khi mất kết nối
    private refreshJob(row: IExportJobRow) {
        if (row.target === EXPORT_TARGET.SHEET) {
            this._submissionService
                .findExportSheetJob(row.jobId)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => this.applySheetJob(row, res));
            return;
        }
        this._submissionService
            .findExportJob(row.jobId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => this.applyJob(row, res));
    }

    // 352 file đã bị dọn → "File đã hết hạn" thay link; lỗi API khác (326…) coi như job lỗi, hiện câu BE trả dưới tên file
    private applyJob(row: IExportJobRow, res: IBaseResponseWithData<ISubmissionExportJob>) {
        if (res.code === SUBMISSION_ERROR_CODE.EXPORT_FILE_EXPIRED) {
            row.status = BACKGROUND_JOB_STATUS.DONE;
            row.isExpired = true;
            row.downloadUrl = null;
            row.readyAt = null;
            return;
        }
        if (!this.isResponseSucceed(res, false)) {
            row.status = BACKGROUND_JOB_STATUS.FAILED;
            row.errorMessage = res.message;
            return;
        }
        row.status = res.data.status;
        row.errorMessage = res.data.errorMessage;
        row.downloadUrl = res.data.downloadUrl;
        row.readyAt = res.data.downloadUrl ? Date.now() : null;
    }

    // Lỗi API (326…) coi như dòng lỗi, hiện câu BE trả dưới dòng (56.12)
    private applySheetJob(row: IExportJobRow, res: IBaseResponseWithData<ISubmissionExportSheetJob>) {
        if (!this.isResponseSucceed(res, false)) {
            row.status = BACKGROUND_JOB_STATUS.FAILED;
            row.errorMessage = res.message;
            return;
        }
        row.status = res.data.status;
        row.errorMessage = res.data.errorMessage;
    }

    private clearSheetNames() {
        this._sheetNamesSubscription?.unsubscribe();
        this.sheetNames = [];
        this.sheetName = null;
    }

    // Link để trống cho người dùng dán (không điền sẵn Sheet của dự án, vì đó là nguồn import), dòng bắt đầu về 1
    private resetSheetTarget() {
        this.clearSheetNames();
        this.createError = null;
        this._requestId = null;
        this.sheetUrl = '';
        this.startRow = 1;
    }

    // Số "Sẽ xuất" theo đúng bộ lọc; đổi lọc nhanh thì bỏ lượt đếm cũ
    private loadCount() {
        this._countSubscription?.unsubscribe();
        this.total = null;
        this._countSubscription = this._submissionService
            .count(this.buildFilter())
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isSucceed(res)) this.total = res.data.total;
            });
    }

    // Lỗi đã toast câu BE trả (trừ khi isShowErrorMsg = false); 337 thì báo màn cha
    private isSucceed(res: IBaseResponse, isShowErrorMsg = true) {
        if (this.isResponseSucceed(res, isShowErrorMsg)) return true;
        if (res.code === SUBMISSION_ERROR_CODE.PROJECT_NOT_MANAGED) this.forbidden.emit();
        return false;
    }

    private buildFilter(): ISubmissionFilter {
        return {
            projectId: this.pair().projectId,
            documentTypeId: this.pair().documentTypeId,
            statusCheck: this.statusCheck ?? undefined,
            statusQa: this.statusQa ?? undefined,
            keyword: this.keyword.value.trim() || undefined,
        };
    }
}
