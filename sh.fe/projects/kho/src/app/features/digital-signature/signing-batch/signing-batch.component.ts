import { Component, DestroyRef, inject, OnDestroy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { AppSelectComponent, BaseComponent, ITableAction, SharedImports, StatusBadge, TblAction, PageHeader } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { ProgressBarModule } from 'primeng/progressbar';
import { SelectButtonModule } from 'primeng/selectbutton';
import { firstValueFrom } from 'rxjs';
import { IViewFondsAccession, IViewFondsListItem } from '@/models/fonds.model';
import { IPluginCertificate } from '@/models/plugin.model';
import { IAccessionSigningSummary } from '@/models/system-signing.model';
import { BackgroundTaskService } from '@/services/background-task.service';
import { FondsService } from '@/services/fonds.service';
import { SystemSigningService } from '@/services/system-signing.service';
import { BACKGROUND_TASK_STATUS } from '@/shared/constants/background-task.constants';
import { ISkippedSigningFile, IViewSigningBatch, IViewSigningBatchFile } from '@/models/signing-batch.model';
import { ITemplatePosition, IViewTemplate, IViewTemplateDetail } from '@/models/template.model';
import { DownloadService } from '@/core/http/download.service';
import { readDroppedFiles } from '@/shared/utils/dropped-folder';
import { readErrorResponse } from '@/shared/utils/file-response';
import { PluginAgentService } from '@/services/plugin-agent.service';
import { SigningBatchService } from '@/services/signing-batch.service';
import { SharedService } from '@/services/shared.service';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { TemplateService } from '@/services/template.service';
import {
    getSigningBatchStatusBadge,
    PADES_LEVEL_B_T,
    PADES_LEVEL_HINT,
    SIGNING_ACCESSION_ID_PARAM,
    SIGNING_BATCH_ID_PARAM,
    SIGNING_FONDS_ID_PARAM,
    SIGNING_BATCH_STATUS,
    SIGNING_FILE_STATUS,
    SIGNING_UPLOAD_CHUNK_SIZE,
    TEMPLATE_COPY_TEXT,
    fixedSignaturePosition,
    isFixedSignatureKind,
    TEMPLATE_KIND,
    TEMPLATE_POSITION_KIND,
    TEMPLATE_URL,
} from '@/shared/constants/digital-signature.constants';
import { PluginSetupDialogComponent } from '../plugin/plugin-setup-dialog.component';
import { PLUGIN_STATE, PluginStateService } from '../plugin/plugin-state.service';
import { SigningEvidenceComponent } from './signing-evidence.component';
import { SigningRunService } from './signing-run.service';
import { TemplatePageCanvasComponent } from '../template/template-page-canvas/template-page-canvas.component';

const FILE_REFRESH_INTERVAL_MS = 3000;
const PREPARE_POLL_INTERVAL_MS = 2000;
const FILES_PAGE_SIZE = 20;

// allowsSigning chỉ nói KeyUsage cho ký; hết hạn, thiếu khoá bí mật hay khoá không nằm trên token thì plugin báo ở reason
export function canUseCertificate(certificate: IPluginCertificate) {
    return certificate.allowsSigning && !certificate.reason;
}

type FileFilter = 'all' | 'done' | 'pending' | 'failed';
// Từ máy: tải PDF lên; Từ kho lưu trữ: hệ thống lấy tệp chưa ký của một lần nạp gói
type BatchSource = 'file' | 'archive';

const FILE_ACTIONS = {
    EVIDENCE: 'evidence',
    DOWNLOAD: 'download',
} as const;

// Tên đợt ký gợi ý theo ngày tạo lô, người dùng sửa được
function defaultSignedFolderName() {
    return `Đợt ký ${new Date().toLocaleDateString('vi-VN')}`;
}

@Component({
    selector: 'app-signing-batch',
    imports: [
        SharedImports,
        PageHeader,
        StatusBadge,
        RouterLink,
        AppSelectComponent,
        TemplatePageCanvasComponent,
        TblAction,
        SelectButtonModule,
        ProgressBarModule,
    ],
    templateUrl: './signing-batch.component.html',
})
export class SigningBatchComponent extends BaseComponent implements OnDestroy {
    private readonly _templateService = inject(TemplateService);
    private readonly _downloadService = inject(DownloadService);
    private readonly _batchService = inject(SigningBatchService);
    private readonly _agent = inject(PluginAgentService);
    private readonly _destroyRef = inject(DestroyRef);
    // Người chỉ có quyền ký văn bản trên kho ký lô hệ thống dựng sẵn, không tự tải file lên
    private readonly _sharedService = inject(SharedService);
    private readonly _fondsService = inject(FondsService);
    private readonly _systemSigningService = inject(SystemSigningService);
    private readonly _backgroundTaskService = inject(BackgroundTaskService);
    readonly canUpload = this._sharedService.isGranted(PermissionConstants.FUNCTION_SIGNING_BATCH_CREATE);
    // Nguồn kho lưu trữ cần chọn được phông để tìm lần nạp
    readonly canSignArchive =
        this._sharedService.isGranted(PermissionConstants.FUNCTION_SYSTEM_SIGN) && this._sharedService.isGranted(PermissionConstants.FUNCTION_FONDS_VIEW);
    readonly sources = [
        ...(this.canUpload ? [{ value: 'file' as BatchSource, label: 'Từ máy' }] : []),
        ...(this.canSignArchive ? [{ value: 'archive' as BatchSource, label: 'Từ kho lưu trữ' }] : []),
    ];
    // null: người chỉ được ký lô hệ thống dựng sẵn, không tự tạo lô
    source: BatchSource | null = this.sources[0]?.value ?? null;
    fondsList: IViewFondsListItem[] = [];
    fondsId: number | null = null;
    accessions: (IViewFondsAccession & { label: string })[] = [];
    accessionId: number | null = null;
    accessionSummary: IAccessionSigningSummary | null = null;
    // Tác vụ nền kiểm từng tệp của lần nạp; xong thì mở lô hoặc báo không còn tệp chưa ký
    prepare: { taskId: number; batchId: number; progress: number; text: string | null } | null = null;
    prepareMessage: string | null = null;
    private _prepareTimer?: ReturnType<typeof setInterval>;
    private _prepareRequestId = crypto.randomUUID();

    readonly pluginState = inject(PluginStateService);
    readonly run = inject(SigningRunService);
    readonly pluginReady = PLUGIN_STATE.READY;
    readonly templateUrl = TEMPLATE_URL;
    readonly archiveKind = TEMPLATE_KIND.ARCHIVE;
    readonly fileStatus = SIGNING_FILE_STATUS;
    readonly batchStatus = SIGNING_BATCH_STATUS;
    readonly padesHint = PADES_LEVEL_HINT;
    readonly pageSize = FILES_PAGE_SIZE;
    // Chỉ file đã ký có bằng chứng và bản ký; file khác không có mục nên không có nút
    readonly fileActions: ITableAction[] = [
        {
            type: FILE_ACTIONS.EVIDENCE,
            label: 'Bằng chứng',
            icon: 'pi pi-shield',
            visible: (file: IViewSigningBatchFile) => file.status === SIGNING_FILE_STATUS.DONE,
        },
        {
            type: FILE_ACTIONS.DOWNLOAD,
            label: 'Tải bản ký',
            icon: 'pi pi-download',
            visible: (file: IViewSigningBatchFile) => file.status === SIGNING_FILE_STATUS.DONE,
        },
    ];
    readonly canUseCertificate = canUseCertificate;
    previewPdf: ArrayBuffer | null = null;
    previewFileName: string | null = null;
    previewError: string | null = null;
    previewTemplate: IViewTemplateDetail | null = null;
    private _previewKey: string | null = null;
    readonly breadcrumbs: MenuItem[] = [{ label: 'Ký số' }, { label: 'Ký số' }];
    // File PDF chọn ở bước đầu, tải lên ngay sau khi tạo lô
    pendingFiles: File[] = [];
    templates: IViewTemplate[] = [];
    // Mẫu bản sao chỉ dùng cho lô hệ thống dựng sẵn, không cho chọn khi tự tạo lô
    selectableTemplates: IViewTemplate[] = [];
    templateId: number | null = null;
    // Tên thư mục chứa file đã ký, bắt buộc
    signedFolderName = defaultSignedFolderName();
    creating = false;

    batch: IViewSigningBatch | null = null;
    // Bước đang xem khi lô còn mới: 2 = tải file, 3 = chứng thư
    stage: 2 | 3 = 2;
    // Lô tạm dừng đang chọn lại chứng thư để ký tiếp
    resuming = false;
    files: IViewSigningBatchFile[] = [];
    skipped: ISkippedSigningFile[] = [];
    // null = không tải; có số = đang tải lượt thứ i trên n
    uploadStep: { current: number; total: number; percent: number } | null = null;
    isDragging = false;
    filter: FileFilter = 'all';
    page = 1;

    certificates: IPluginCertificate[] = [];
    certificatesLoading = false;
    certificatesError: string | null = null;
    thumbprint: string | null = null;
    isOwnerConfirmed = false;

    private _filesTimer: ReturnType<typeof setInterval> | null = null;

    get current() {
        return this.run.batch ?? this.batch;
    }

    get steps() {
        return [
            { title: 'Mẫu chữ ký', hint: 'Chọn kiểu ký' },
            { title: 'File cần ký', hint: 'Tải PDF lên' },
            { title: 'Chứng thư', hint: 'Chọn token và xác nhận' },
            { title: 'Ký', hint: 'Theo dõi tiến độ' },
        ];
    }

    get selectedTemplate() {
        return this.templates.find((template) => template.id === this.templateId) ?? null;
    }

    get batchTemplate() {
        return this.templates.find((template) => template.id === this.batch?.templateId) ?? null;
    }

    get selectedCertificate() {
        return this.certificates.find((certificate) => certificate.thumbprint === this.thumbprint) ?? null;
    }

    get isFixedSignature() {
        return isFixedSignatureKind(this.batchTemplate?.kind);
    }

    get isCopyPreview() {
        return this.previewTemplate?.kind === TEMPLATE_KIND.COPY;
    }

    // Tên in trên chữ ký là chủ chứng thư; bản sao có xác thực in chữ BẢN SAO
    get previewName() {
        return this.isCopyPreview ? TEMPLATE_COPY_TEXT : this.selectedCertificate?.commonName ?? 'Tên người ký';
    }

    // Số file còn phải ký lấy theo số liệu lô (file đang ký dở và file lỗi đều được ký lại khi bắt đầu),
    // không đếm từ danh sách file vì danh sách có thể cũ; đây cũng là số lượt xin plugin, thiếu lượt thì file bị đánh lỗi
    get remainingFiles() {
        return this.batch ? Math.max(0, this.batch.totalFiles - this.batch.signedFiles) : 0;
    }

    get isNew() {
        return this.batch?.status === SIGNING_BATCH_STATUS.NEW && !this.run.running;
    }

    // 1 chưa có lô, 2 tải file, 3 chứng thư, 4 ký, 5 xong
    get currentStep() {
        if (!this.batch) return 1;
        if (this.resuming) return 3;
        if (this.isNew) return this.stage;
        return this.batch.status === SIGNING_BATCH_STATUS.DONE ? 5 : 4;
    }

    // Lô dừng giữa chừng (tạm dừng, lỗi) được ký tiếp bằng cách mở phiên mới
    get canResume() {
        return !!this.batch && !this.run.running && [SIGNING_BATCH_STATUS.PAUSED, SIGNING_BATCH_STATUS.FAILED].includes(this.batch.status as 5 | 4);
    }

    get canStart() {
        return this.pluginState.state === PLUGIN_STATE.READY && !!this.selectedCertificate && canUseCertificate(this.selectedCertificate) && this.isOwnerConfirmed && this.remainingFiles > 0;
    }

    get progressPercent() {
        const batch = this.current;
        return batch && batch.totalFiles > 0 ? Math.round(((batch.signedFiles + batch.failedFiles) / batch.totalFiles) * 100) : 0;
    }

    get pendingCount() {
        return this.files.filter((file) => file.status === SIGNING_FILE_STATUS.PENDING || file.status === SIGNING_FILE_STATUS.SIGNING).length;
    }

    get remainingMinutes() {
        const speed = this.run.filesPerMinute;
        return speed ? Math.max(1, Math.ceil(this.pendingCount / speed)) : null;
    }

    get batchBadge() {
        return getSigningBatchStatusBadge(this.current?.status ?? SIGNING_BATCH_STATUS.NEW);
    }

    get filteredFiles() {
        return this.files.filter((file) => {
            switch (this.filter) {
                case 'done':
                    return file.status === SIGNING_FILE_STATUS.DONE;
                case 'pending':
                    return file.status === SIGNING_FILE_STATUS.PENDING || file.status === SIGNING_FILE_STATUS.SIGNING;
                case 'failed':
                    return file.status === SIGNING_FILE_STATUS.FAILED;
                default:
                    return true;
            }
        });
    }

    get pagedFiles() {
        return this.filteredFiles.slice((this.page - 1) * this.pageSize, this.page * this.pageSize);
    }

    get pageCount() {
        return Math.max(1, Math.ceil(this.filteredFiles.length / this.pageSize));
    }

    get counts() {
        const done = this.files.filter((file) => file.status === SIGNING_FILE_STATUS.DONE);
        return {
            all: this.files.length,
            done: done.length,
            pending: this.pendingCount,
            failed: this.files.filter((file) => file.status === SIGNING_FILE_STATUS.FAILED).length,
            longTerm: done.filter((file) => file.padesLevel && file.padesLevel !== PADES_LEVEL_B_T).length,
            timestampOnly: done.filter((file) => file.padesLevel === PADES_LEVEL_B_T).length,
        };
    }

    override ngOnInit() {
        this._templateService
            .findPaging({ pageNumber: this.START_PAGE_NUMBER, pageSize: -1, keyword: '' })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.templates = res.data.items;
                    this.selectableTemplates = this.templates.filter((template) => template.kind !== TEMPLATE_KIND.COPY);
                    this.templateId ??= this.selectableTemplates[0]?.id ?? null;
                    if (this.source === 'archive') this.selectArchiveTemplate();
                }
            });

        // Vòng ký có thể đang chạy từ lần vào trước (service gốc): lấy lại lô đó thay vì hỏi máy chủ.
        // Lô hệ thống dựng sẵn (ký văn bản trên kho) mở theo batchId trên đường dẫn
        const batchId = Number(this._activatedRoute.snapshot.queryParamMap.get(SIGNING_BATCH_ID_PARAM));
        if (this.run.batch) {
            this.openBatch(this.run.batch);
        } else if (batchId) {
            this._batchService
                .findById(batchId)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => this.isResponseSucceed(res) && this.openBatch(res.data));
        } else {
            this.preselectAccession();
            this._batchService
                .findRunning()
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => res.data && this.openBatch(res.data));
        }
        this.pluginState.check().then((state) => this.promptPluginOnce(state));
        // Vòng ký đã dừng (rút token) mà máy chủ chốt trạng thái lô chậm hơn: hỏi lại cả trạng thái, không chỉ danh sách file
        this._filesTimer = setInterval(() => this.batch && this.shouldRefreshFiles() && (this.run.running ? this.loadFiles() : this.afterRun()), FILE_REFRESH_INTERVAL_MS);
    }

    ngOnDestroy() {
        if (this._filesTimer) {
            clearInterval(this._filesTimer);
        }
        if (this._prepareTimer) {
            clearInterval(this._prepareTimer);
        }
    }

    onSourceChange(source: BatchSource) {
        this.source = source;
        if (source !== 'archive') return;
        this.selectArchiveTemplate();
        if (!this.fondsList.length) {
            this._fondsService
                .findPaging({ pageNumber: this.START_PAGE_NUMBER, pageSize: -1, keyword: '' })
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => this.isResponseSucceed(res) && (this.fondsList = res.data.items));
        }
    }

    // Văn bản lưu trữ mặc định ký bằng mẫu TT05 có sẵn (góc trên bên phải trang đầu), người dùng chọn mẫu khác được
    private selectArchiveTemplate() {
        this.templateId = (this.templates.find((template) => template.kind === TEMPLATE_KIND.ARCHIVE) ?? this.templates[0])?.id ?? this.templateId;
    }

    // Mở từ tab Lần nạp của phông (?fondsId=&accessionId=): chọn sẵn nguồn kho lưu trữ, phông và lần nạp
    private preselectAccession() {
        const query = this._activatedRoute.snapshot.queryParamMap;
        const fondsId = Number(query.get(SIGNING_FONDS_ID_PARAM));
        const accessionId = Number(query.get(SIGNING_ACCESSION_ID_PARAM));
        if (!this.canSignArchive || !fondsId) {
            if (this.source === 'archive') this.onSourceChange('archive');
            return;
        }
        this.onSourceChange('archive');
        this.fondsId = fondsId;
        this.onFondsChange(accessionId || null);
    }

    onFondsChange(accessionId: number | null = null) {
        this.accessions = [];
        this.accessionId = null;
        this.accessionSummary = null;
        this.prepareMessage = null;
        if (!this.fondsId) return;
        this._fondsService
            .findAccessions(this.fondsId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.accessions = res.data
                    .filter((accession) => accession.documentCount > 0)
                    .map((accession) => ({
                        ...accession,
                        label: `Lần nạp ${accession.accessionNo ?? '#' + accession.id} · ${accession.agencyName} · ${accession.documentCount} văn bản`,
                    }));
                if (accessionId && this.accessions.some((accession) => accession.id === accessionId)) {
                    this.accessionId = accessionId;
                    this.onAccessionChange();
                }
            });
    }

    onAccessionChange() {
        this.accessionSummary = null;
        this.prepareMessage = null;
        if (!this.accessionId) return;
        this._systemSigningService
            .findAccessionSummary(this.accessionId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => this.isResponseSucceed(res) && (this.accessionSummary = res.data));
    }

    openAccessionBatch(batchId: number) {
        this._batchService
            .findById(batchId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.stage = 2;
                this.openBatch(res.data);
            });
    }

    // Tạo lô rỗng rồi chờ tác vụ nền đưa tệp chưa ký vào; tệp đã có chữ ký giữ nguyên
    createAccessionBatch() {
        if (!this.templateId || !this.accessionId) return;
        this.creating = true;
        this.prepareMessage = null;
        this._systemSigningService
            .createForAccession({ accessionId: this.accessionId, templateId: this.templateId, requestId: this._prepareRequestId })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                this.creating = false;
                if (!this.isResponseSucceed(res)) return;
                this.prepare = { taskId: res.data.backgroundTaskId, batchId: res.data.signingBatchId, progress: 0, text: null };
                this._prepareTimer = setInterval(() => this.pollPrepare(), PREPARE_POLL_INTERVAL_MS);
            });
    }

    private pollPrepare() {
        const prepare = this.prepare;
        if (!prepare) return;
        this._backgroundTaskService
            .findById(prepare.taskId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return;
                prepare.progress = res.data.progress;
                prepare.text = res.data.progressText;
                const done = res.data.status === BACKGROUND_TASK_STATUS.SUCCEEDED || res.data.status === BACKGROUND_TASK_STATUS.FAILED;
                if (!done) return;
                clearInterval(this._prepareTimer);
                this._prepareRequestId = crypto.randomUUID();
                if (res.data.status === BACKGROUND_TASK_STATUS.FAILED) {
                    this.prepare = null;
                    this.prepareMessage = res.data.errorMessage;
                    return;
                }
                // Không còn tệp chưa ký thì máy chủ bỏ lô rỗng: không tìm thấy lô nghĩa là không có gì để ký
                this._batchService
                    .findById(prepare.batchId)
                    .pipe(takeUntilDestroyed(this._destroyRef))
                    .subscribe((batch) => {
                        this.prepare = null;
                        if (batch.status === 1 && batch.data.totalFiles > 0) {
                            this.stage = 2;
                            this.openBatch(batch.data);
                        } else {
                            this.prepareMessage = `${prepare.text ?? ''}. Không có tệp chưa ký nào để đưa vào lô.`;
                        }
                    });
            });
    }

    onPickPending(event: Event) {
        const input = event.target as HTMLInputElement;
        this.addPending(Array.from(input.files ?? []));
        input.value = '';
    }

    async onDropPending(event: DragEvent) {
        event.preventDefault();
        this.isDragging = false;
        try {
            this.addPending(await readDroppedFiles(event));
        } catch {
            this.messageError('Không đọc được thư mục, hãy dùng nút Chọn thư mục');
        }
    }

    // Chọn thư mục kéo theo mọi loại file: chỉ giữ PDF, bỏ trùng tên (máy chủ không nhận hai file trùng tên trong lô)
    private addPending(files: File[]) {
        const names = new Set(this.pendingFiles.map((file) => file.name.toLowerCase()));
        const accepted = files.filter((file) => file.name.toLowerCase().endsWith('.pdf') && names.add(file.name.toLowerCase()));
        this.pendingFiles = [...this.pendingFiles, ...accepted];
        const dropped = files.length - accepted.length;
        if (dropped > 0) {
            this.messageWarning(`${dropped} file bị bỏ qua (không phải PDF hoặc trùng tên).`);
        }
    }

    createBatch() {
        if (!this.templateId) {
            this.messageWarning('Chọn mẫu chữ ký trước.');
            return;
        }
        if (!this.signedFolderName.trim()) {
            this.messageWarning('Nhập tên đợt ký.');
            return;
        }
        this.creating = true;
        this._batchService
            .create({ templateId: this.templateId, signedFolderName: this.signedFolderName.trim() })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                this.creating = false;
                if (this.isResponseSucceed(res)) {
                    this.stage = 2;
                    this.openBatch(res.data);
                    if (this.pendingFiles.length > 0) {
                        const pending = this.pendingFiles;
                        this.pendingFiles = [];
                        this.upload(pending);
                    }
                }
            });
    }

    // Popup cài plugin: bấm chip trạng thái / nút Cài plugin; đóng với true thì đọc lại chứng thư
    openPluginSetup() {
        this._dialogService
            .open(PluginSetupDialogComponent, { header: 'Cài plugin ký số', width: '34rem', modal: true, closable: true, dismissableMask: true })
            ?.onClose.subscribe((ready: boolean) => ready && this.loadCertificates());
    }

    goStage(stage: 2 | 3) {
        this.stage = stage;
        if (stage === 3) {
            this.pluginState.check();
            this.loadCertificates();
            this.loadPreview();
        }
    }

    // Khối chữ ký số của mẫu TT05 do máy chủ đặt cố định, mẫu thường dùng vị trí đã cấu hình
    get previewLockedPositions(): ITemplatePosition[] {
        return isFixedSignatureKind(this.previewTemplate?.kind) ? [{ kind: TEMPLATE_POSITION_KIND.DIGITAL_SIGNATURE, ...fixedSignaturePosition(this.previewTemplate?.kind) }] : [];
    }

    // Vẽ tới trang cuối có khối chữ ký để khối đặt ở trang sau trang 1 vẫn thấy được
    get previewPageCount() {
        return Math.max(1, ...this.previewPositions.map((position) => position.pageNumber), ...this.previewLockedPositions.map((position) => position.pageNumber));
    }

    get previewPositions(): ITemplatePosition[] {
        const template = this.previewTemplate;
        if (!template) return [];
        return template.positions.filter((position) => !(isFixedSignatureKind(template.kind) && position.kind === TEMPLATE_POSITION_KIND.DIGITAL_SIGNATURE));
    }

    // Trang đầu của file đầu tiên còn phải ký, vẽ kèm khối chữ ký theo mẫu của lô; chỉ tải lại khi đổi lô hoặc đổi file
    private loadPreview() {
        const batch = this.batch;
        const file = this.files.find((item) => item.status !== SIGNING_FILE_STATUS.DONE);
        if (!batch) return;
        if (!file) {
            this._previewKey = null;
            this.previewPdf = null;
            this.previewFileName = null;
            this.previewError = 'Lô không còn file nào chờ ký để xem trước.';
            return;
        }
        const key = `${batch.id}:${file.id}`;
        if (key === this._previewKey) return;
        this._previewKey = key;
        this.previewFileName = file.fileName;
        this.previewError = null;
        this.previewPdf = null;
        if (this.previewTemplate?.id !== batch.templateId) {
            this._templateService
                .findById(batch.templateId)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => (this.previewTemplate = res.status === 1 ? res.data : null));
        }
        this._downloadService
            .get(this._batchService.sourceFileUrl(batch.id, file.id))
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: async (response) => {
                    const error = await readErrorResponse(response);
                    if (key !== this._previewKey) return;
                    if (error || !response.body) {
                        // Bỏ khoá để lần vào lại bước Chứng thư tải lại, lỗi có thể chỉ là tạm thời (kho / link ngoài)
                        this._previewKey = null;
                        this.previewError = error?.message ?? 'Không tải được file để xem trước.';
                        return;
                    }
                    this.previewPdf = await response.body.arrayBuffer();
                },
                error: () => {
                    if (key !== this._previewKey) return;
                    this._previewKey = null;
                    this.previewError = 'Không tải được file để xem trước.';
                },
            });
    }

    onFilesSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const files = Array.from(input.files ?? []);
        input.value = '';
        this.upload(files);
    }

    async onDrop(event: DragEvent) {
        event.preventDefault();
        this.isDragging = false;
        try {
            const files = await readDroppedFiles(event);
            const pdfFiles = files.filter((file) => file.name.toLowerCase().endsWith('.pdf'));
            if (pdfFiles.length < files.length) this.messageWarning(`${files.length - pdfFiles.length} file bị bỏ qua (không phải PDF).`);
            this.upload(pdfFiles);
        } catch {
            this.messageError('Không đọc được thư mục, hãy dùng nút Chọn thư mục');
        }
    }

    // Gửi tuần tự từng lượt ≤ 200 file: hai lượt song song sẽ lấy trùng số thứ tự; file bị bỏ hiện kèm lý do
    async upload(files: File[]) {
        if (!this.batch || !this.isNew || files.length === 0) return;
        const chunks: File[][] = [];
        for (let i = 0; i < files.length; i += SIGNING_UPLOAD_CHUNK_SIZE) {
            chunks.push(files.slice(i, i + SIGNING_UPLOAD_CHUNK_SIZE));
        }
        this.skipped = [];

        for (let index = 0; index < chunks.length; index++) {
            this.uploadStep = { current: index + 1, total: chunks.length, percent: Math.round((index / chunks.length) * 100) };
            try {
                const res = await firstValueFrom(this._batchService.addFiles(this.batch.id, chunks[index]));
                if (res.status !== 1) {
                    this.messageError(res.message);
                    break;
                }
                this.batch = res.data;
                this.skipped = [...this.skipped, ...res.data.skippedFiles];
            } catch {
                this.messageError(`Tải lên lỗi ở lượt ${index + 1}/${chunks.length}. Các lượt trước đã nhận, chọn lại file còn thiếu.`);
                break;
            }
        }
        this.uploadStep = null;
        this.loadFiles();
        if (this.skipped.length > 0) {
            this.messageWarning(`${this.skipped.length} file không được nhận, xem lý do bên dưới.`);
        }
    }

    removeFile(file: IViewSigningBatchFile) {
        if (!this.batch) return;
        this._batchService
            .removeFile(this.batch.id, file.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.batch = res.data;
                    this.loadFiles();
                }
            });
    }

    async loadCertificates() {
        this.certificatesLoading = true;
        this.certificatesError = null;
        try {
            const res = await firstValueFrom(this._agent.getCertificates());
            this.certificates = res.status === 1 ? res.data.certificates : [];
            this.certificatesError = res.status === 1 ? null : res.message;
            if (!this.certificates.some((certificate) => certificate.thumbprint === this.thumbprint && canUseCertificate(certificate))) {
                this.thumbprint = this.certificates.find(canUseCertificate)?.thumbprint ?? null;
            }
        } catch {
            this.certificates = [];
            this.certificatesError = 'Không đọc được danh sách chứng thư. Kiểm tra plugin ký số đang chạy.';
        }
        this.certificatesLoading = false;
    }

    selectCertificate(certificate: IPluginCertificate) {
        if (canUseCertificate(certificate)) {
            this.thumbprint = certificate.thumbprint;
        }
    }

    async start() {
        const batch = this.batch;
        const certificate = this.selectedCertificate;
        if (!batch || !certificate || !this.canStart) return;
        this.resuming = false;
        await this.run.run(batch, certificate, this.remainingFiles, this.isOwnerConfirmed);
        this.afterRun();
    }

    // Ký tiếp: chọn lại chứng thư rồi mở phiên mới ở bước 3
    resume() {
        this.resuming = true;
        this.goStage(3);
    }

    pause() {
        if (!this.batch) return;
        this.run.pause(this.batch.id).then(() => this.afterRun());
    }

    cancel() {
        if (!this.batch) return;
        this.confirmDelete({ header: 'Huỷ lô', message: 'Huỷ lô này? File đã ký được giữ, file chưa ký sẽ không ký nữa.', acceptLabel: 'Huỷ lô' }, () => {
            this.run.stop();
            this._batchService
                .cancel(this.batch!.id)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã huỷ lô')) {
                        this.run.attach(res.data);
                        this.batch = res.data;
                        this.afterRun();
                    }
                });
        });
    }

    newBatch() {
        this.run.attach(null);
        this.batch = null;
        this.files = [];
        this.skipped = [];
        this.thumbprint = null;
        this.isOwnerConfirmed = false;
        this.signedFolderName = defaultSignedFolderName();
        this.filter = 'all';
        this.page = 1;
        this.stage = 2;
        this.resuming = false;
    }

    setFilter(filter: FileFilter) {
        this.filter = filter;
        this.page = 1;
    }

    onFileAction(type: string, file: IViewSigningBatchFile) {
        if (type === FILE_ACTIONS.EVIDENCE) {
            this.openEvidence(file);
        } else if (type === FILE_ACTIONS.DOWNLOAD) {
            this.downloadSigned(file);
        }
    }

    downloadSigned(file: IViewSigningBatchFile) {
        if (!this.batch) return;
        this._batchService
            .getSignedFileUrl(this.batch.id, file.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    window.open(res.data, '_blank');
                }
            });
    }

    // Hộp bằng chứng dạng ngăn kéo bên phải
    openEvidence(file: IViewSigningBatchFile) {
        this._dialogService.open(SigningEvidenceComponent, {
            header: 'Bằng chứng ký số',
            position: 'right',
            width: '30rem',
            height: '100%',
            modal: true,
            closable: true,
            dismissableMask: true,
            data: { file, batch: this.current, onDownload: () => this.downloadSigned(file) },
        });
    }

    isLowLevel(file: IViewSigningBatchFile) {
        return file.status === SIGNING_FILE_STATUS.DONE && file.padesLevel === PADES_LEVEL_B_T;
    }

    // Vào màn mà plugin chưa sẵn sàng thì nhắc một lần, không bật lại mỗi lần đổi bước
    private promptPluginOnce(state: string) {
        if (state !== PLUGIN_STATE.READY && state !== PLUGIN_STATE.CHECKING && !this.pluginState.hasPrompted) {
            this.pluginState.hasPrompted = true;
            this.openPluginSetup();
        }
    }

    private openBatch(batch: IViewSigningBatch) {
        this.batch = batch;
        this.run.attach(this.run.running ? this.run.batch : batch);
        this.loadFiles();
        this.loadCertificates();
    }

    private loadFiles() {
        if (!this.batch) return;
        this._batchService
            .getFiles(this.batch.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (res.status === 1) {
                    this.files = res.data;
                    if (this.currentStep === 3) this.loadPreview();
                }
            });
    }

    // Bảng file chỉ tự làm mới khi lô đang ký, tránh gọi thừa khi đứng yên
    private shouldRefreshFiles() {
        return this.run.running || this.batch?.status === SIGNING_BATCH_STATUS.SIGNING;
    }

    private async afterRun() {
        if (!this.batch) return;
        const res = await firstValueFrom(this._batchService.getProgress(this.batch.id));
        if (res.status === 1) {
            this.batch = { ...this.batch, ...res.data };
            // Phần đầu màn đọc lô của vòng ký: vòng đã dừng mà không cập nhật theo thì còn hiện trạng thái cũ
            if (!this.run.running && this.run.batch?.id === this.batch.id) {
                this.run.batch = this.batch;
            }
        }
        this.loadFiles();
    }
}
