import { HttpEventType } from '@angular/common/http';
import { Component, DestroyRef, EventEmitter, inject, Input, Output } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { BaseComponent, SharedImports, StatusBadge } from '@app/ui';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { ProgressBarModule } from 'primeng/progressbar';
import { filter, finalize, merge, Subscription, tap, timer } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { IPackageRange, ISubmissionAttachment, ISubmissionAttachments, ISubmissionPackage, ISubmissionPackages } from '@/models/submission-package.model';
import { SubmissionPackageService } from '@/services/submission-package.service';
import {
    ACCESSION_PACKAGE_STATUS,
    ARCHIVE_IMPORT_MAX_TOTAL_BYTES,
    findBadge,
    formatFileSize,
    SUBMISSION_PACKAGE_STATUSES,
} from '@/shared/constants/archive.constants';
import { BACKGROUND_TASK_STATUS } from '@/shared/constants/background-task.constants';
import { REALTIME_EVENT } from '@/shared/constants/realtime.constants';
import { ATTACHMENT_ACCEPT, ATTACHMENT_EXTENSIONS, ATTACHMENT_KINDS, REGISTRATION_STATUS } from '@/shared/constants/submission.constants';
import { pollWhileDisconnected } from '@/shared/utils/realtime-poll';

type UploadRow = { file: File } & IPackageRange;

// Mã còn thiếu hiện tối đa ngần này, còn lại ghi "và n mã nữa"
const MISSING_CODES_SHOWN = 50;
// Hỏi lại danh sách gói sau khi bắt đầu nghe tác vụ, phòng tác vụ xong trước lúc nghe
const RECHECK_DELAY_MS = 3000;

// Tab Gói đã nộp của đăng ký (TT05 Đ22): nộp nhiều ZIP kèm khoảng số mục lục, theo dõi tác vụ kiểm qua SignalR,
// đối chiếu mục lục và tài liệu kèm theo
@Component({
    selector: 'app-registration-packages',
    imports: [SharedImports, StatusBadge, DialogModule, InputNumberModule, ProgressBarModule],
    templateUrl: './registration-packages.component.html',
})
export class RegistrationPackagesComponent extends BaseComponent {
    private readonly _packageService = inject(SubmissionPackageService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _realtimeStatus$ = toObservable(this._realtimeService.status);
    private readonly _destroyRef = inject(DestroyRef);
    private _watchSubscription?: Subscription;
    private _watchedTaskIds = new Set<number>();
    // Giữ nguyên khi bấm lại sau lỗi mạng để BE trả lượt cũ, không tạo gói trùng
    private _requestId = crypto.randomUUID();

    @Input({ required: true }) registrationId!: number;
    // Viên chức nộp hộ bằng nút "Nộp gói (trực tiếp)" ở đầu trang chi tiết nên ẩn nút trong tab
    @Input() showUploadButton = true;
    // Trạng thái đăng ký đổi (gói đầu → Đang nộp, đủ mục lục → Chờ tiếp nhận): màn chi tiết tải lại
    @Output() statusChanged = new EventEmitter<void>();

    readonly formatFileSize = formatFileSize;
    readonly attachmentKinds = ATTACHMENT_KINDS;
    readonly attachmentAccept = ATTACHMENT_ACCEPT;
    readonly maxTotalBytes = ARCHIVE_IMPORT_MAX_TOTAL_BYTES;
    readonly missingShown = MISSING_CODES_SHOWN;

    data: ISubmissionPackages | null = null;
    attachments: ISubmissionAttachments | null = null;
    expandedIds = new Set<number>();
    showMissing = false;
    taskTexts = new Map<number, string>();

    uploadVisible = false;
    uploadRows: UploadRow[] = [];
    uploading = false;
    uploadPercent = 0;
    isDragOver = false;
    attachmentBusyKind: number | null = null;

    override ngOnInit(): void {
        this.load();
        this.loadAttachments();
    }

    get packages() {
        return this.data?.packages ?? [];
    }

    get catalogCount() {
        return this.data?.catalogCount ?? 0;
    }

    get missingCount() {
        return this.data?.missingCodes.length ?? 0;
    }

    get isComplete() {
        return !!this.data && this.missingCount === 0 && this.data.registrationStatus >= REGISTRATION_STATUS.WAITING_RECEIVE;
    }

    get uploadTotalBytes() {
        return this.uploadRows.reduce((sum, row) => sum + row.file.size, 0);
    }

    get isUploadOverSize() {
        return this.uploadTotalBytes > ARCHIVE_IMPORT_MAX_TOTAL_BYTES;
    }

    // Khai từ – đến phải đủ cả hai hoặc bỏ trống cả hai, Từ ≤ Đến, trong số dòng mục lục; BE kiểm lại (1055)
    rangeError(row: UploadRow) {
        if (row.fromNo == null && row.toNo == null) return null;
        if (row.fromNo == null || row.toNo == null) return 'Khai đủ Từ số và Đến số, hoặc để trống cả hai';
        if (row.fromNo < 1 || row.toNo > this.catalogCount) return `Số thứ tự trong khoảng 1–${this.catalogCount}`;
        if (row.fromNo > row.toNo) return 'Từ số phải nhỏ hơn hoặc bằng Đến số';
        return null;
    }

    get canUploadSubmit() {
        return !this.uploading && this.uploadRows.length > 0 && !this.isUploadOverSize && this.uploadRows.every((row) => !this.rangeError(row));
    }

    badge(item: ISubmissionPackage) {
        return findBadge(SUBMISSION_PACKAGE_STATUSES, item.status);
    }

    isChecking(item: ISubmissionPackage) {
        return item.status === ACCESSION_PACKAGE_STATUS.CHECKING;
    }

    canDelete(item: ISubmissionPackage) {
        return !!this.data?.canUpload && item.status === ACCESSION_PACKAGE_STATUS.FAILED;
    }

    rangeText(item: ISubmissionPackage) {
        return item.fromNo != null && item.toNo != null ? `${item.fromNo}–${item.toNo}` : '—';
    }

    hasDetail(item: ISubmissionPackage) {
        return item.errors.length > 0 || item.warnings.length > 0;
    }

    toggle(item: ISubmissionPackage) {
        if (this.expandedIds.has(item.id)) this.expandedIds.delete(item.id);
        else this.expandedIds.add(item.id);
    }

    attachmentsOf(kind: number) {
        return (this.attachments?.items ?? []).filter((item) => item.kind === kind);
    }

    load() {
        this._packageService
            .findPackages(this.registrationId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return;
                const previousStatus = this.data?.registrationStatus;
                this.data = res.data;
                if (previousStatus !== undefined && previousStatus !== res.data.registrationStatus) this.statusChanged.emit();
                this.watchChecking();
            });
    }

    loadAttachments() {
        this._packageService
            .findAttachments(this.registrationId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) this.attachments = res.data;
            });
    }

    openUpload() {
        this.uploadRows = [];
        this.uploadPercent = 0;
        this._requestId = crypto.randomUUID();
        this.uploadVisible = true;
    }

    onFilesSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        this.addFiles(Array.from(input.files ?? []));
        input.value = '';
    }

    onDragOver(event: DragEvent) {
        event.preventDefault();
        this.isDragOver = !this.uploading;
    }

    onDrop(event: DragEvent) {
        event.preventDefault();
        this.isDragOver = false;
        if (!this.uploading) this.addFiles(Array.from(event.dataTransfer?.files ?? []));
    }

    removeRow(index: number) {
        this.uploadRows = this.uploadRows.filter((_, i) => i !== index);
    }

    submitUpload() {
        if (!this.canUploadSubmit) return;
        this.uploading = true;
        this.uploadPercent = 0;
        this._packageService
            .upload(
                this.registrationId,
                this.uploadRows.map((row) => row.file),
                this.uploadRows.map((row) => ({ fromNo: row.fromNo, toNo: row.toNo })),
                this._requestId,
            )
            .pipe(
                finalize(() => (this.uploading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: (event) => {
                    if (event.type === HttpEventType.UploadProgress && event.total) {
                        this.uploadPercent = Math.round((event.loaded * 100) / event.total);
                        return;
                    }
                    if (event.type !== HttpEventType.Response) return;
                    const res = event.body;
                    if (!res || !this.isResponseSucceed(res)) return;
                    this.uploadVisible = false;
                    this.messageSuccess(`Đã nộp ${res.data.packageIds.length} gói, hệ thống đang kiểm`);
                    this.load();
                },
                error: () => this.messageError('Tải lên không thành công, hãy thử lại'),
            });
    }

    deletePackage(item: ISubmissionPackage) {
        this.confirmDelete({ header: 'Xóa gói lỗi', message: `Xóa gói ${item.fileName}? Tệp ZIP đã tải lên cũng bị xoá.` }, () => {
            this._packageService
                .deletePackage(item.id)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (!this.isResponseSucceed(res)) return;
                    this.messageSuccess('Đã xóa gói');
                    this.load();
                });
        });
    }

    onAttachmentSelected(kind: number, event: Event) {
        const input = event.target as HTMLInputElement;
        const files = Array.from(input.files ?? []);
        input.value = '';
        if (!files.length) return;
        if (files.some((file) => !ATTACHMENT_EXTENSIONS.some((ext) => file.name.toLowerCase().endsWith(ext)))) {
            this.messageWarning('Chỉ nhận tệp PDF, DOCX, XLSX');
            return;
        }
        this.attachmentBusyKind = kind;
        this._packageService
            .uploadAttachments(this.registrationId, kind, files)
            .pipe(
                finalize(() => (this.attachmentBusyKind = null)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.messageSuccess('Đã tải tài liệu kèm theo');
                this.loadAttachments();
            });
    }

    openAttachment(item: ISubmissionAttachment) {
        this._packageService
            .findAttachmentUrl(item.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) window.open(res.data, '_blank', 'noopener');
            });
    }

    deleteAttachment(item: ISubmissionAttachment) {
        this.confirmDelete({ header: 'Xóa tài liệu kèm theo', message: `Xóa ${item.fileName}?` }, () => {
            this._packageService
                .deleteAttachment(item.id)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (!this.isResponseSucceed(res)) return;
                    this.messageSuccess('Đã xóa tài liệu kèm theo');
                    this.loadAttachments();
                });
        });
    }

    private addFiles(files: File[]) {
        const zips = files.filter((file) => file.name.toLowerCase().endsWith('.zip'));
        if (zips.length < files.length) this.messageWarning('Chỉ nhận tệp .zip');
        const names = new Set(this.uploadRows.map((row) => row.file.name));
        this.uploadRows = [...this.uploadRows, ...zips.filter((file) => !names.has(file.name)).map((file) => ({ file, fromNo: null, toNo: null }))];
    }

    // Nghe tác vụ của các gói Đang kiểm qua SignalR (mất kết nối thì tải lại danh sách gói); tác vụ xong thì tải lại.
    // Không gọi API tác vụ nền: cơ quan nộp không có quyền xem tác vụ nền, trạng thái gói đã đủ cho biết kiểm xong chưa
    private watchChecking() {
        const taskIds = new Set(this.packages.filter((item) => this.isChecking(item) && item.backgroundTaskId).map((item) => item.backgroundTaskId!));
        const same = taskIds.size === this._watchedTaskIds.size && [...taskIds].every((id) => this._watchedTaskIds.has(id));
        if (same) return;
        this._watchSubscription?.unsubscribe();
        this._watchedTaskIds = taskIds;
        if (!taskIds.size) return;
        const pushed$ = this._realtimeService.on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED).pipe(filter((event) => taskIds.has(event.id)));
        this._watchSubscription = merge(
            pushed$.pipe(
                tap((event) => {
                    if (event.progressText) this.taskTexts.set(event.id, event.progressText);
                }),
                filter((event) => event.status === BACKGROUND_TASK_STATUS.SUCCEEDED || event.status === BACKGROUND_TASK_STATUS.FAILED),
            ),
            // Tác vụ có thể đã xong trước khi đăng ký nghe: hỏi lại một lần
            timer(RECHECK_DELAY_MS),
            pollWhileDisconnected(this._realtimeStatus$),
        )
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.load());
    }
}
