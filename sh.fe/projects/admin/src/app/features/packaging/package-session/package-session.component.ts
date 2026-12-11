import { HttpEventType } from '@angular/common/http';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { MenuItem } from 'primeng/api';
import { PaginatorModule, PaginatorState } from 'primeng/paginator';
import { SelectButtonModule } from 'primeng/selectbutton';
import { ProgressBarModule } from 'primeng/progressbar';
import { SkeletonModule } from 'primeng/skeleton';
import { catchError, concat, EMPTY, filter, finalize, forkJoin, merge, mergeMap, Observable, of, Subscription, switchMap, takeWhile, throttleTime, timer } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import {
    IPackageBuild,
    IPackageBuildProgress,
    IPackageDocument,
    IPackageSessionProgress,
    IPackageUploadIssue,
    IViewPackageSessionResult,
} from '@/models/package-session.model';
import { PackageSessionService } from '@/services/package-session.service';
import { BaseComponent } from '@/shared/base/base.component';
import { BACKGROUND_TASK_STATUS, BACKGROUND_TASK_STATUSES, BACKGROUND_TASK_URL } from '@/shared/constants/background-task.constants';
import { PageHeader } from '@/shared/components/page-header/page-header.component';
import {
    PACKAGE_BUILD_STATUS,
    PACKAGE_CONFIG_URL,
    PACKAGE_DATA_EXTENSIONS,
    PACKAGE_DOCUMENT_PAGE_SIZE,
    PACKAGE_DOCUMENT_TYPE_OPTIONS,
    PACKAGE_EXCEL_EXTENSION,
    PACKAGE_FILE_ROLE_EXCEL,
    PACKAGE_LEGACY_EXCEL_EXTENSION,
    PACKAGE_MAX_DOCUMENT_BYTES,
    PACKAGE_MAX_MEDIA_BYTES,
    PACKAGE_METADATA_TYPE,
    PACKAGE_OFFICE_LOCK_FILE_PREFIX,
    PACKAGE_PDF_EXTENSION,
    PACKAGE_SESSION_BUILDABLE_STATUSES,
    PACKAGE_SESSION_CONCLUSIONS,
    PACKAGE_SESSION_ERROR_CODE,
    PACKAGE_SESSION_STATUS,
    PACKAGE_SESSION_STORAGE_KEY,
    PACKAGE_SYSTEM_FILE_NAMES,
    PACKAGE_TYPE,
    PACKAGE_TYPE_OPTIONS,
    PACKAGE_UPLOAD_MAX_BYTES,
    PACKAGE_UPLOAD_MAX_FILES,
} from '@/shared/constants/package-session.constants';
import { REALTIME_EVENT, REALTIME_STATUS } from '@/shared/constants/realtime.constants';
import { JOB_POLL_MS } from '@/shared/constants/submission.constants';
import { IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { IFolderFile, readDroppedFolder } from '@/shared/utils/dropped-folder';
import { SharedImports } from '@/shared/import.shared';
import { pollWhileDisconnected } from '@/shared/utils/realtime-poll';
import { IPackageBuildDialogData, PackageBuildDialogComponent } from './package-build-dialog/package-build-dialog.component';
import { PackageDossierTableComponent } from './package-dossier-table/package-dossier-table.component';
import { PackageSheetReportComponent } from './package-sheet-report/package-sheet-report.component';

const PHASE = {
    IDLE: 'idle',
    UPLOADING: 'uploading',
    // Phiên đã tạo nhưng chưa start: tải dở, hoặc start bị từ chối
    PENDING: 'pending',
    CHECKING: 'checking',
    LOADING_RESULT: 'loading-result',
    RESULT: 'result',
} as const;

type Phase = (typeof PHASE)[keyof typeof PHASE];
type ResultTab = 'result' | 'packages';

interface IScannedFile extends IFolderFile {
    name: string;
}

interface IFolderScan {
    excels: IScannedFile[];
    documents: IScannedFile[];
    skipped: (IScannedFile & { note?: string })[];
    oversized: IScannedFile[];
}

const SHOWN_FILE_NAMES = 5;

@Component({
    selector: 'app-package-session',
    imports: [SharedImports, PageHeader, RouterLink, SelectButtonModule, SkeletonModule, ProgressBarModule, PaginatorModule, PackageSheetReportComponent, PackageDossierTableComponent],
    templateUrl: './package-session.component.html',
    host: { '(window:beforeunload)': 'onBeforeUnload($event)' },
})
export class PackageSessionComponent extends BaseComponent {
    private readonly _packageSessionService = inject(PackageSessionService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _realtimeStatus$ = toObservable(this._realtimeService.status);
    private _uploadSubscription?: Subscription;
    private _pollSubscription?: Subscription;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Đóng gói' }, { label: 'Kiểm tra & đóng gói' }];
    readonly phases = PHASE;
    readonly packageTypeOptions = PACKAGE_TYPE_OPTIONS;
    readonly documentTypeOptions = PACKAGE_DOCUMENT_TYPE_OPTIONS;
    readonly packageConfigUrl = PACKAGE_CONFIG_URL;
    readonly buildStatuses = PACKAGE_BUILD_STATUS;
    readonly sessionStatuses = PACKAGE_SESSION_STATUS;
    readonly documentPageSize = PACKAGE_DOCUMENT_PAGE_SIZE;
    readonly shownFileNames = SHOWN_FILE_NAMES;
    readonly backgroundTaskUrl = BACKGROUND_TASK_URL;
    readonly taskStatuses = BACKGROUND_TASK_STATUS;

    packageType: number = PACKAGE_TYPE.SIP_HOSO;
    documentTypes = new Set<number>([PACKAGE_METADATA_TYPE.TEXT]);
    folderName: string | null = null;
    selectedFiles: IFolderFile[] = [];
    // Đang kéo thư mục qua vùng Thư mục hồ sơ
    isDragOver = false;
    scan: IFolderScan = { excels: [], documents: [], skipped: [], oversized: [] };

    phase: Phase = PHASE.IDLE;
    sessionId: number | null = null;
    batches: IScannedFile[][] = [];
    batchIndex = 0;
    uploadedBytes = 0;
    totalUploadBytes = 0;
    failedBatchIndex: number | null = null;
    // Mọi lô của thư mục đang chọn đã lên BE: start lỗi thì bấm lại chỉ start, không gửi trùng file
    uploadDone = false;
    uploadIssues: IPackageUploadIssue[] = [];

    progress: IPackageSessionProgress | null = null;
    result: IViewPackageSessionResult | null = null;
    outsideFiles: IPackageDocument[] = [];
    outsidePageNumber = 1;
    buildProgress: IPackageBuildProgress | null = null;
    packages: IPackageBuild[] = [];
    packagesLoading = false;
    activeTab: ResultTab = 'result';

    get isLocked() {
        return this.sessionId !== null;
    }

    get canPickFolder() {
        return this.phase === PHASE.IDLE || this.phase === PHASE.PENDING;
    }

    get canStart() {
        return this.canPickFolder && !!this.folderName && this.documentTypes.size > 0;
    }

    get isBuilding() {
        return this.buildProgress?.buildStatus === PACKAGE_BUILD_STATUS.RUNNING;
    }

    get hasBuildableDossier() {
        return !!this.result?.dossiers.some((dossier) => dossier.status !== PACKAGE_SESSION_STATUS.FAILED);
    }

    get canBuild() {
        return !!this.result && PACKAGE_SESSION_BUILDABLE_STATUSES.includes(this.result.status) && this.hasBuildableDossier && !this.isBuilding;
    }

    get conclusion() {
        return this.result ? (PACKAGE_SESSION_CONCLUSIONS[this.result.status] ?? this.result.status) : '';
    }

    get packageTypeLabel() {
        const packageType = this.result?.packageType ?? this.packageType;
        return PACKAGE_TYPE_OPTIONS.find((option) => option.value === packageType)?.label ?? '';
    }

    get uploadPercent() {
        return this.totalUploadBytes ? Math.min(100, (this.uploadedBytes / this.totalUploadBytes) * 100) : 0;
    }

    get checkPercent() {
        return this.progress?.totalDocument ? (this.progress.doneDocument / this.progress.totalDocument) * 100 : 0;
    }

    // Tác vụ nền của lượt kiểm / dựng đang theo dõi: lấy từ lần hỏi tiến độ gần nhất
    get runningTask(): { id: number; status: number | null } | null {
        const source = this.phase === PHASE.CHECKING ? this.progress : this.isBuilding ? this.buildProgress : null;
        return source?.backgroundTaskId ? { id: source.backgroundTaskId, status: source.backgroundTaskStatus } : null;
    }

    get isTaskWaiting() {
        return this.runningTask?.status === BACKGROUND_TASK_STATUS.WAITING;
    }

    get runningTaskStatusLabel() {
        const status = this.runningTask?.status;
        return BACKGROUND_TASK_STATUSES.find((item) => item.value === status)?.label ?? '';
    }

    get buildPercent() {
        return this.buildProgress?.buildTotal ? (this.buildProgress.buildDone / this.buildProgress.buildTotal) * 100 : 0;
    }

    get pagedOutsideFiles() {
        const start = (this.outsidePageNumber - 1) * PACKAGE_DOCUMENT_PAGE_SIZE;
        return this.outsideFiles.slice(start, start + PACKAGE_DOCUMENT_PAGE_SIZE);
    }

    override ngOnInit(): void {
        const storedId = Number(this.readStoredSessionId());
        if (storedId > 0) this.restoreSession(storedId);
    }

    onBeforeUnload(event: BeforeUnloadEvent) {
        if (this.phase === PHASE.UPLOADING) event.preventDefault();
    }

    countDossiers(status: string) {
        return this.result?.dossiers.filter((dossier) => dossier.status === status).length ?? 0;
    }

    toggleDocumentType(metadataType: number) {
        if (this.isLocked) return;
        if (!this.documentTypes.delete(metadataType)) this.documentTypes.add(metadataType);
        this.scanFolder();
    }

    onPackageTypeChange(packageType: number) {
        this.packageType = packageType;
        this.scanFolder();
    }

    // Chọn lại thư mục thì thay toàn bộ; xoá value để chọn lại đúng thư mục cũ vẫn nhận change
    onFolderSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const files = Array.from(input.files ?? []).map((file) => ({ file, relativePath: file.webkitRelativePath }));
        input.value = '';
        if (!files.length) return;
        this.applyFolder(files);
    }

    // Luôn chặn mặc định để thả nhầm lúc đang tải lên không làm trình duyệt mở file rời trang
    onFolderDragOver(event: DragEvent) {
        event.preventDefault();
        if (event.dataTransfer) event.dataTransfer.dropEffect = this.canPickFolder ? 'copy' : 'none';
        this.isDragOver = this.canPickFolder;
    }

    // Di chuột sang phần tử con vẫn trong vùng thả thì giữ trạng thái
    onFolderDragLeave(event: DragEvent) {
        if ((event.currentTarget as HTMLElement).contains(event.relatedTarget as Node | null)) return;
        this.isDragOver = false;
    }

    // Chỉ nhận đúng một thư mục; lấy entry ngay trong sự kiện vì DataTransfer hết hiệu lực sau lần await đầu
    async onFolderDrop(event: DragEvent) {
        event.preventDefault();
        this.isDragOver = false;
        if (!this.canPickFolder) return;
        const entries = Array.from(event.dataTransfer?.items ?? []).map((item) => item.webkitGetAsEntry());
        const folder = entries.length === 1 && entries[0]?.isDirectory ? (entries[0] as FileSystemDirectoryEntry) : null;
        if (!folder) {
            this.messageWarning('Kéo thả đúng một thư mục hồ sơ');
            return;
        }
        try {
            const files = await readDroppedFolder(folder);
            if (!files.length) {
                this.messageWarning('Thư mục không có file nào');
                return;
            }
            this.applyFolder(files);
        } catch {
            this.messageError('Không đọc được thư mục, hãy dùng nút Chọn thư mục');
        }
    }

    clearFolder() {
        this.selectedFiles = [];
        this.folderName = null;
        this.uploadDone = false;
        this.scanFolder();
    }

    formatBytes(bytes: number) {
        if (bytes >= 1024 * 1024 * 1024) return `${(bytes / 1024 / 1024 / 1024).toLocaleString('vi-VN', { maximumFractionDigits: 2 })} GB`;
        if (bytes >= 1024 * 1024) return `${(bytes / 1024 / 1024).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} MB`;
        return `${Math.max(1, Math.round(bytes / 1024)).toLocaleString('vi-VN')} KB`;
    }

    fileNames(files: IScannedFile[]) {
        return files.slice(0, SHOWN_FILE_NAMES).map((item) => item.name).join(', ');
    }

    startCheck() {
        if (!this.canStart) return;
        if (this.sessionId !== null) {
            if (this.uploadDone) this.startSession();
            else this.uploadFrom(0);
            return;
        }
        const metadataTypes = [PACKAGE_METADATA_TYPE.PACKAGE, ...[...this.documentTypes].sort((a, b) => a - b)];
        this.phase = PHASE.UPLOADING;
        this._packageSessionService
            .create({ packageType: this.packageType, metadataTypes })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    if (!this.isResponseSucceed(res)) {
                        this.phase = PHASE.IDLE;
                        return;
                    }
                    this.sessionId = res.data.id;
                    this.writeStoredSessionId(res.data.id);
                    this.uploadFrom(0);
                },
                error: () => (this.phase = PHASE.IDLE),
            });
    }

    // Gửi tuần tự từ lô index; lỗi mạng dừng ở lô đó để "Thử lại lô này" gửi lại đúng lô
    uploadFrom(index: number) {
        if (index === 0) {
            this.batches = this.buildBatches();
            this.totalUploadBytes = this.batches.flat().reduce((sum, item) => sum + item.file.size, 0);
            this.uploadIssues = [];
        }
        this.phase = PHASE.UPLOADING;
        this.failedBatchIndex = null;
        this.batchIndex = index;
        if (index >= this.batches.length) {
            this.uploadDone = true;
            this.startSession();
            return;
        }
        const batch = this.batches[index];
        const batchBytes = batch.reduce((sum, item) => sum + item.file.size, 0);
        const sentBefore = this.batches.slice(0, index).flat().reduce((sum, item) => sum + item.file.size, 0);
        this.uploadedBytes = sentBefore;
        this._uploadSubscription = this._packageSessionService
            .addFiles(
                this.sessionId!,
                batch.map((item) => item.file),
                batch.map((item) => item.relativePath),
            )
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (event) => {
                    if (event.type === HttpEventType.UploadProgress && event.total) {
                        // event.total gồm cả phần đầu multipart nên quy về số byte file của lô
                        this.uploadedBytes = sentBefore + (batchBytes * event.loaded) / event.total;
                        return;
                    }
                    if (event.type !== HttpEventType.Response) return;
                    const res = event.body;
                    if (!res || !this.isResponseSucceed(res)) {
                        this.phase = PHASE.PENDING;
                        return;
                    }
                    this.uploadIssues.push(...res.data.skipped, ...res.data.rejected);
                    this.uploadFrom(index + 1);
                },
                error: () => (this.failedBatchIndex = index),
            });
    }

    retryBatch() {
        if (this.failedBatchIndex !== null) this.uploadFrom(this.failedBatchIndex);
    }

    cancelSession() {
        this._confirmationService.confirm({
            header: 'Huỷ phiên',
            message: 'Huỷ phiên kiểm tra này? File đã tải lên sẽ bị xoá.',
            closable: true,
            closeOnEscape: true,
            icon: 'pi pi-exclamation-triangle',
            rejectButtonProps: { label: 'Thoát', severity: 'secondary', outlined: true },
            acceptButtonProps: { label: 'Huỷ phiên', severity: 'danger' },
            accept: () => {
                this._uploadSubscription?.unsubscribe();
                this._pollSubscription?.unsubscribe();
                const sessionId = this.sessionId!;
                this._packageSessionService
                    .cancel(sessionId)
                    .pipe(takeUntilDestroyed(this._destroyRef))
                    .subscribe((res) => {
                        if (this.isResponseSucceed(res, false) || res.code === PACKAGE_SESSION_ERROR_CODE.SESSION_NOT_FOUND) {
                            this.clearStoredSessionId();
                            this.resetSession();
                            this.messageSuccess('Đã huỷ phiên');
                            return;
                        }
                        // Job vừa kiểm xong trước khi huỷ: hiện kết quả thay vì báo lỗi
                        if (res.code === PACKAGE_SESSION_ERROR_CODE.SESSION_FINISHED) {
                            this.loadResult(sessionId);
                            return;
                        }
                        this.messageError(res.message);
                    });
            },
        });
    }

    restartSession() {
        this.confirmAction(
            { header: 'Kiểm lại', message: 'Bắt đầu phiên mới? Kết quả và gói của phiên này vẫn giữ tới khi hết hạn nhưng màn sẽ không mở lại.' },
            () => {
                this.clearStoredSessionId();
                this.resetSession();
            },
        );
    }

    openBuildDialog() {
        if (!this.canBuild) return;
        const data: IPackageBuildDialogData = { result: this.result! };
        const ref = this._dialogService.open(PackageBuildDialogComponent, {
            header: `Đóng gói ${this.packageTypeLabel}`,
            width: '520px',
            modal: true,
            closable: true,
            data,
        });
        ref?.onClose.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((buildProgress?: IPackageBuildProgress) => {
            if (!buildProgress) return;
            this.buildProgress = buildProgress;
            this.packages = [];
            this.pollBuild(this.result!.id);
        });
    }

    // Link tải ký sẵn chỉ sống 1 giờ nên mỗi lần mở tab gói lấy lại danh sách
    openTab(tab: ResultTab) {
        this.activeTab = tab;
        if (tab === 'packages' && this.sessionId !== null) this.loadPackages(this.sessionId);
    }

    downloadPackage(item: IPackageBuild) {
        window.open(item.downloadUrl, '_blank', 'noopener');
    }

    onOutsidePageChange(event: PaginatorState) {
        this.outsidePageNumber = (event.page ?? 0) + 1;
    }

    // Ô chọn thư mục và kéo thả cùng thay toàn bộ thư mục đang chọn
    private applyFolder(files: IFolderFile[]) {
        this.selectedFiles = files;
        this.folderName = files[0].relativePath.split('/')[0] || null;
        this.uploadDone = false;
        this.scanFolder();
    }

    // Đếm theo đúng luật nhận file của BE: file hệ thống / file khoá Office bỏ qua trước tiên ("~$x.xlsx" không phải Excel metadata),
    // .xlsx là Excel, .xls và đuôi ngoài loại đã tick bị bỏ qua, quá cỡ không gửi
    private scanFolder() {
        const accepted = new Set([...this.documentTypes].flatMap((metadataType) => PACKAGE_DATA_EXTENSIONS[metadataType] ?? []));
        if (this.packageType === PACKAGE_TYPE.DIP) accepted.add(PACKAGE_PDF_EXTENSION);
        const mediaExtensions = PACKAGE_DATA_EXTENSIONS[PACKAGE_METADATA_TYPE.MEDIA];
        const scan: IFolderScan = { excels: [], documents: [], skipped: [], oversized: [] };
        for (const { file, relativePath } of this.selectedFiles) {
            const name = relativePath.slice(relativePath.lastIndexOf('/') + 1);
            const dotIndex = name.lastIndexOf('.');
            const extension = dotIndex >= 0 ? name.slice(dotIndex).toLowerCase() : '';
            const item: IScannedFile = { file, relativePath, name };
            if (PACKAGE_SYSTEM_FILE_NAMES.includes(name.toLowerCase()) || name.startsWith(PACKAGE_OFFICE_LOCK_FILE_PREFIX)) {
                scan.skipped.push(item);
            } else if (extension === PACKAGE_EXCEL_EXTENSION) {
                scan.excels.push(item);
            } else if (extension === PACKAGE_LEGACY_EXCEL_EXTENSION) {
                scan.skipped.push({ ...item, note: 'Excel cũ, lưu lại .xlsx' });
            } else if (!accepted.has(extension)) {
                scan.skipped.push(item);
            } else if (file.size > (mediaExtensions.includes(extension) ? PACKAGE_MAX_MEDIA_BYTES : PACKAGE_MAX_DOCUMENT_BYTES)) {
                scan.oversized.push(item);
            } else {
                scan.documents.push(item);
            }
        }
        this.scan = scan;
    }

    // Mỗi lô ≤ PACKAGE_UPLOAD_MAX_FILES file và ≤ PACKAGE_UPLOAD_MAX_BYTES; Excel gửi trước để lô đầu đã có metadata
    private buildBatches() {
        const batches: IScannedFile[][] = [];
        let current: IScannedFile[] = [];
        let currentBytes = 0;
        for (const item of [...this.scan.excels, ...this.scan.documents]) {
            if (current.length && (current.length >= PACKAGE_UPLOAD_MAX_FILES || currentBytes + item.file.size > PACKAGE_UPLOAD_MAX_BYTES)) {
                batches.push(current);
                current = [];
                currentBytes = 0;
            }
            current.push(item);
            currentBytes += item.file.size;
        }
        if (current.length) batches.push(current);
        return batches;
    }

    private startSession() {
        this._packageSessionService
            .start(this.sessionId!)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    if (this.isResponseSucceed(res, false)) {
                        this.progress = res.data;
                        this.pollProgress(res.data.id);
                        return;
                    }
                    this.phase = PHASE.PENDING;
                    if (res.code === PACKAGE_SESSION_ERROR_CODE.SESSION_START_INVALID) this.messageError('Chưa có Excel hoặc file tài liệu hợp lệ');
                    else if (res.code === PACKAGE_SESSION_ERROR_CODE.BACKGROUND_JOB_UNAVAILABLE) this.messageError('Máy chủ chạy nền chưa sẵn sàng');
                    else this.messageError(res.message);
                },
                error: () => (this.phase = PHASE.PENDING),
            });
    }

    // Mở lại màn: phiên hết hạn / đã dọn (706) thì quên id; tải dở thì hiện banner; đang kiểm hỏi tiếp; đã xong tải kết quả
    private restoreSession(sessionId: number) {
        this._packageSessionService
            .getProgress(sessionId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) {
                    if (res.code === PACKAGE_SESSION_ERROR_CODE.SESSION_NOT_FOUND) this.clearStoredSessionId();
                    else this.messageError(res.message);
                    return;
                }
                this.sessionId = sessionId;
                this.progress = res.data;
                if (res.data.status === PACKAGE_SESSION_STATUS.PENDING || res.data.status === PACKAGE_SESSION_STATUS.RUNNING) {
                    this.phase = res.data.status === PACKAGE_SESSION_STATUS.PENDING ? PHASE.PENDING : PHASE.CHECKING;
                    this.restoreConfig(sessionId);
                    if (res.data.status === PACKAGE_SESSION_STATUS.RUNNING) this.pollProgress(sessionId);
                    return;
                }
                this.loadResult(sessionId);
            });
    }

    // Lấy lại chuẩn + loại tài liệu của phiên để thẻ cấu hình (đang khoá) hiện đúng
    private restoreConfig(sessionId: number) {
        this._packageSessionService
            .getResult(sessionId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) this.applySessionConfig(res.data);
            });
    }

    private applySessionConfig(result: IViewPackageSessionResult) {
        this.packageType = result.packageType;
        const metadataTypes = result.metadataTypes.split(',').map(Number);
        this.documentTypes = new Set(metadataTypes.filter((metadataType) => metadataType !== PACKAGE_METADATA_TYPE.PACKAGE));
    }

    private pollProgress(sessionId: number) {
        this.phase = PHASE.CHECKING;
        this.watchTask(
            () => this._packageSessionService.getProgress(sessionId),
            () => this.progress?.backgroundTaskId ?? null,
            (res) => this.isResponseSucceed(res, false) && res.data.status === PACKAGE_SESSION_STATUS.RUNNING,
            (res) => {
                if (!this.isResponseSucceed(res, false)) {
                    if (res.code === PACKAGE_SESSION_ERROR_CODE.SESSION_NOT_FOUND) {
                        this.clearStoredSessionId();
                        this.resetSession();
                    }
                    this.messageError(res.message);
                    return;
                }
                this.progress = res.data;
                if (res.data.status === PACKAGE_SESSION_STATUS.RUNNING) return;
                if (res.data.status === PACKAGE_SESSION_STATUS.PENDING) this.phase = PHASE.PENDING;
                else this.loadResult(sessionId);
            },
        );
    }

    // Hỏi tiến độ ngay, rồi mỗi BackgroundTaskUpdated của đúng tác vụ hỏi lại một lần (sự kiện chỉ là tín hiệu, số liệu lấy từ API).
    // Tin phát lúc mất kết nối không tới: nối lại thì hỏi một lần, mất kết nối thì hỏi định kỳ. Tác vụ vừa chốt mà phiên chưa kịp chốt
    // thì hỏi bù một lần sau JOB_POLL_MS kẻo màn treo vì không còn sự kiện nào. Dựng gói báo gần mỗi giây nên sự kiện gộp tối đa một lần / JOB_POLL_MS
    // (giữ lần cuối). Một lần hỏi lỗi mạng chỉ bỏ lần đó, không dừng theo dõi. Dừng khi isRunning sai (lần cuối vẫn gọi handle)
    private watchTask<T>(
        fetch: () => Observable<IBaseResponseWithData<T>>,
        taskId: () => number | null,
        isRunning: (res: IBaseResponseWithData<T>) => boolean,
        handle: (res: IBaseResponseWithData<T>) => void,
    ) {
        this._pollSubscription?.unsubscribe();
        const event$ = this._realtimeService.on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED).pipe(
            filter((event) => event.id === taskId()),
            throttleTime(JOB_POLL_MS, undefined, { leading: true, trailing: true }),
            mergeMap((event) =>
                event.status === BACKGROUND_TASK_STATUS.SUCCEEDED || event.status === BACKGROUND_TASK_STATUS.FAILED ? concat(of(0), timer(JOB_POLL_MS)) : of(0),
            ),
        );
        const reconnected$ = this._realtimeStatus$.pipe(filter((status, index) => index > 0 && status === REALTIME_STATUS.CONNECTED));
        this._pollSubscription = merge(of(0), event$, reconnected$, pollWhileDisconnected(this._realtimeStatus$))
            .pipe(
                switchMap(() => fetch().pipe(catchError(() => EMPTY))),
                takeWhile(isRunning, true),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(handle);
    }

    // Kết quả + file lỗi ngoài gói + trạng thái dựng; BE không lọc được dossierId rỗng nên lấy hết file lỗi rồi lọc ở FE
    private loadResult(sessionId: number) {
        this.phase = PHASE.LOADING_RESULT;
        this.sessionId = sessionId;
        forkJoin({
            result: this._packageSessionService.getResult(sessionId),
            failed: this._packageSessionService.findDocumentPaging(sessionId, { status: PACKAGE_SESSION_STATUS.FAILED, pageNumber: this.START_PAGE_NUMBER, pageSize: -1 }),
            build: this._packageSessionService.getBuildProgress(sessionId),
            progress: this._packageSessionService.getProgress(sessionId),
        })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: ({ result, failed, build, progress }) => {
                    if (!this.isResponseSucceed(result)) {
                        if (result.code === PACKAGE_SESSION_ERROR_CODE.SESSION_NOT_FOUND) {
                            this.clearStoredSessionId();
                            this.resetSession();
                        }
                        return;
                    }
                    this.result = result.data;
                    this.applySessionConfig(result.data);
                    // Lỗi của file Excel đã hiện ở khối báo cáo sheet, không lặp lại ở thẻ file ngoài gói
                    this.outsideFiles = this.isResponseSucceed(failed, false)
                        ? failed.data.items.filter((document) => document.dossierId === null && document.fileRole !== PACKAGE_FILE_ROLE_EXCEL)
                        : [];
                    this.outsidePageNumber = 1;
                    if (this.isResponseSucceed(progress, false)) this.progress = progress.data;
                    this.buildProgress = this.isResponseSucceed(build, false) && build.data.buildStatus ? build.data : null;
                    this.phase = PHASE.RESULT;
                    if (this.isBuilding) this.pollBuild(sessionId);
                    else if (this.buildProgress) this.loadPackages(sessionId);
                },
                error: () => (this.phase = PHASE.RESULT),
            });
    }

    // Dựng xong (kể cả lỗi) thì tải lại kết quả để cột Ghi chú có lỗi dựng của từng gói
    private pollBuild(sessionId: number) {
        this.watchTask(
            () => this._packageSessionService.getBuildProgress(sessionId),
            () => this.buildProgress?.backgroundTaskId ?? null,
            (res) => this.isResponseSucceed(res, false) && res.data.buildStatus === PACKAGE_BUILD_STATUS.RUNNING,
            (res) => {
                if (!this.isResponseSucceed(res)) return;
                this.buildProgress = res.data;
                if (res.data.buildStatus === PACKAGE_BUILD_STATUS.RUNNING) return;
                this.reloadResult(sessionId);
                if (res.data.buildStatus === PACKAGE_BUILD_STATUS.DONE) this.openTab('packages');
            },
        );
    }

    private reloadResult(sessionId: number) {
        this._packageSessionService
            .getResult(sessionId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.result = res.data;
            });
    }

    private loadPackages(sessionId: number) {
        this.packagesLoading = true;
        this._packageSessionService
            .getPackages(sessionId)
            .pipe(
                finalize(() => (this.packagesLoading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.packages = res.data;
            });
    }

    // Về khung trống: bỏ phiên và thư mục, giữ chuẩn + loại tài liệu đã chọn
    private resetSession() {
        this._uploadSubscription?.unsubscribe();
        this._pollSubscription?.unsubscribe();
        this.phase = PHASE.IDLE;
        this.sessionId = null;
        this.batches = [];
        this.failedBatchIndex = null;
        this.uploadIssues = [];
        this.progress = null;
        this.result = null;
        this.outsideFiles = [];
        this.buildProgress = null;
        this.packages = [];
        this.activeTab = 'result';
        this.clearFolder();
    }

    // localStorage có thể bị chặn (chế độ riêng tư): khi đó chỉ không nhớ phiên qua F5
    private readStoredSessionId() {
        try {
            return localStorage.getItem(PACKAGE_SESSION_STORAGE_KEY);
        } catch {
            return null;
        }
    }

    private writeStoredSessionId(sessionId: number) {
        try {
            localStorage.setItem(PACKAGE_SESSION_STORAGE_KEY, String(sessionId));
        } catch {
            return;
        }
    }

    private clearStoredSessionId() {
        try {
            localStorage.removeItem(PACKAGE_SESSION_STORAGE_KEY);
        } catch {
            return;
        }
    }
}
