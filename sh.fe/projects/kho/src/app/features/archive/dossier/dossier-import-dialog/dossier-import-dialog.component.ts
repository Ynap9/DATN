import { HttpEventType } from '@angular/common/http';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { AppSelectComponent, BaseComponent, SharedImports, StatusBadge } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { ProgressBarModule } from 'primeng/progressbar';
import { filter, merge, Subscription, switchMap } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IArchiveImport, IArchiveImportPackage, IFondsForImport } from '@/models/accession.model';
import { IAgencySelect } from '@/models/agency.model';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { AgencyService } from '@/services/agency.service';
import { ArchiveImportService } from '@/services/archive-import.service';
import { BackgroundTaskService } from '@/services/background-task.service';
import {
    ACCESSION_PACKAGE_STATUS,
    ACCESSION_PACKAGE_STATUSES,
    ARCHIVE_IMPORT_MAX_TOTAL_BYTES,
    findBadge,
    formatFileSize,
} from '@/shared/constants/archive.constants';
import { BACKGROUND_TASK_STATUS } from '@/shared/constants/background-task.constants';
import { REALTIME_EVENT } from '@/shared/constants/realtime.constants';
import { pollWhileDisconnected } from '@/shared/utils/realtime-poll';

const PHASE = {
    FORM: 'form',
    UPLOADING: 'uploading',
    PROCESSING: 'processing',
    DONE: 'done',
} as const;

type Phase = (typeof PHASE)[keyof typeof PHASE];

// Đuôi tệp trong gói: lỗi "tệp: nội dung" tách được thành cột Tệp | Lỗi
const FILE_PREFIX_PATTERN = /^([^\s:]+\.(xml|pdf)): (.+)$/i;

// Nạp nhiều ZIP SIP một lần: tải lên (thanh %) → tác vụ nền kiểm và nạp (SignalR) → kết quả theo từng ZIP
@Component({
    selector: 'app-dossier-import-dialog',
    imports: [SharedImports, AppSelectComponent, ProgressBarModule, StatusBadge],
    templateUrl: './dossier-import-dialog.component.html',
})
export class DossierImportDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _archiveImportService = inject(ArchiveImportService);
    private readonly _agencyService = inject(AgencyService);
    private readonly _backgroundTaskService = inject(BackgroundTaskService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _realtimeStatus$ = toObservable(this._realtimeService.status);
    private readonly _destroyRef = inject(DestroyRef);
    private _watchSubscription?: Subscription;
    // Giữ nguyên khi bấm lại sau lỗi mạng để BE trả lần nộp cũ, không tạo trùng
    private _requestId = crypto.randomUUID();

    readonly phases = PHASE;
    readonly formatFileSize = formatFileSize;
    readonly maxTotalBytes = ARCHIVE_IMPORT_MAX_TOTAL_BYTES;

    fonds = new FormControl<number | null>(null, Validators.required);
    agency = new FormControl<number | null>(null, Validators.required);
    fondsOptions: (IFondsForImport & { label: string })[] = [];
    agencyOptions: (IAgencySelect & { label: string })[] = [];
    files: File[] = [];
    isDragOver = false;

    phase: Phase = PHASE.FORM;
    uploadPercent = 0;
    taskPercent = 0;
    taskText: string | null = null;
    accessionId: number | null = null;
    result: IArchiveImport | null = null;
    detail: IArchiveImportPackage | null = null;

    override ngOnInit(): void {
        this._archiveImportService
            .findFondsForImport()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.fondsOptions = res.data.map((fonds) => ({ ...fonds, label: `${fonds.code} · ${fonds.name}` }));
                const preset = this.fondsOptions.find((fonds) => fonds.id === this._config.data?.fondsId) ?? (this.fondsOptions.length === 1 ? this.fondsOptions[0] : null);
                if (preset) {
                    this.fonds.setValue(preset.id);
                    this.onFondsChange();
                }
            });
        this._agencyService
            .findForSelect()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.agencyOptions = res.data.map((agency) => ({ ...agency, label: `${agency.code} · ${agency.name}` }));
                this.onFondsChange();
            });
    }

    get totalBytes() {
        return this.files.reduce((sum, file) => sum + file.size, 0);
    }

    get isOverSize() {
        return this.totalBytes > ARCHIVE_IMPORT_MAX_TOTAL_BYTES;
    }

    get selectedFonds() {
        return this.fondsOptions.find((fonds) => fonds.id === this.fonds.value) ?? null;
    }

    get canSubmit() {
        // Ô cơ quan bị khoá thì FormControl không còn valid nên kiểm theo giá trị
        return this.phase === PHASE.FORM && this.fonds.valid && this.agency.getRawValue() !== null && this.files.length > 0 && !this.isOverSize;
    }

    // Nhãn bước theo tiến độ: BE gộp kiểm gói và nạp vào một tác vụ, dựng AIP chạy sau khi lưu
    get stepLabel() {
        if (this.phase === PHASE.UPLOADING) return 'Đang tải lên';
        if (this.taskPercent >= 100) return 'Đang dựng gói AIP';
        return this.taskText ? `Đang kiểm gói và nạp · ${this.taskText}` : 'Chờ chạy tác vụ kiểm gói';
    }

    // Phông có cơ quan hình thành: tự điền và khoá cơ quan nộp; phông sưu tập: chọn trong cơ quan đang hoạt động
    onFondsChange() {
        const agencyId = this.selectedFonds?.agencyId ?? null;
        if (agencyId) {
            this.agency.setValue(agencyId);
            this.agency.disable();
            // Cơ quan đã ngừng nộp không có trong danh sách đang hoạt động: vẫn hiện tên theo id
            if (!this.agencyOptions.some((agency) => agency.id === agencyId)) {
                this._agencyService
                    .findForSelect(true)
                    .pipe(takeUntilDestroyed(this._destroyRef))
                    .subscribe((res) => {
                        const agency = this.isResponseSucceed(res, false) ? res.data.find((item) => item.id === agencyId) : null;
                        if (agency) this.agencyOptions = [...this.agencyOptions, { ...agency, label: `${agency.code} · ${agency.name}` }];
                    });
            }
        } else {
            if (this.agency.disabled) this.agency.setValue(null);
            this.agency.enable();
        }
    }

    onFilesSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        this.addFiles(Array.from(input.files ?? []));
        input.value = '';
    }

    onDragOver(event: DragEvent) {
        event.preventDefault();
        this.isDragOver = this.phase === PHASE.FORM;
    }

    onDrop(event: DragEvent) {
        event.preventDefault();
        this.isDragOver = false;
        if (this.phase !== PHASE.FORM) return;
        this.addFiles(Array.from(event.dataTransfer?.files ?? []));
    }

    removeFile(index: number) {
        this.files = this.files.filter((_, i) => i !== index);
    }

    submit() {
        if (!this.canSubmit) return;
        this.phase = PHASE.UPLOADING;
        this.uploadPercent = 0;
        this._archiveImportService
            .create(this.fonds.value!, this.agency.getRawValue()!, this.files, this._requestId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (event) => {
                    if (event.type === HttpEventType.UploadProgress && event.total) {
                        this.uploadPercent = Math.round((event.loaded * 100) / event.total);
                        return;
                    }
                    if (event.type !== HttpEventType.Response) return;
                    const res = event.body;
                    if (!res || !this.isResponseSucceed(res)) {
                        this.phase = PHASE.FORM;
                        return;
                    }
                    this.accessionId = res.data.accessionId;
                    this.phase = PHASE.PROCESSING;
                    if (res.data.backgroundTaskId) this.watchTask(res.data.backgroundTaskId);
                    else this.loadResult();
                },
                error: () => {
                    this.phase = PHASE.FORM;
                    this.messageError('Tải lên không thành công, hãy thử lại');
                },
            });
    }

    badge(item: IArchiveImportPackage) {
        return findBadge(ACCESSION_PACKAGE_STATUSES, item.status);
    }

    // Chữ cột Kết quả: đạt thì số văn bản + cảnh báo, lỗi thì số lỗi
    resultText(item: IArchiveImportPackage) {
        if (item.status === ACCESSION_PACKAGE_STATUS.PASSED) {
            return `Đã nạp ${item.documentCount} văn bản` + (item.warnings.length ? ` · ${item.warnings.length} cảnh báo` : '');
        }
        if (item.status === ACCESSION_PACKAGE_STATUS.FAILED) return `Lỗi ${item.errors.length}`;
        return this.badge(item).label;
    }

    hasDetail(item: IArchiveImportPackage) {
        return item.errors.length > 0 || item.warnings.length > 0;
    }

    // Lỗi "tệp: nội dung" tách cột; lỗi chung của gói để cột Tệp trống
    errorRows(item: IArchiveImportPackage) {
        return item.errors.map((error) => {
            const match = FILE_PREFIX_PATTERN.exec(error);
            return match ? { file: match[1], message: match[3] } : { file: '', message: error };
        });
    }

    get summary() {
        const result = this.result;
        if (!result) return '';
        const passed = result.packages.filter((item) => item.status === ACCESSION_PACKAGE_STATUS.PASSED).length;
        const parts = [`${passed} / ${result.packageCount} ZIP đã nạp`];
        if (result.pendingDuplicateCount) parts.push(`${result.pendingDuplicateCount} chờ xử lý trùng`);
        if (result.skippedCount) parts.push(`${result.skippedCount} bỏ do trùng`);
        if (result.failedPackageCount) parts.push(`${result.failedPackageCount} lỗi`);
        const head = result.accessionNo ? `Lần nộp số ${result.accessionNo} của ${result.agencyName}` : `Lần nạp của ${result.agencyName} không được cấp số`;
        return `${head}: ${parts.join(', ')} · ${result.dossierCount} hồ sơ, ${result.documentCount} văn bản`;
    }

    close() {
        this._ref.close(this.phase !== PHASE.FORM);
    }

    private addFiles(files: File[]) {
        const zips = files.filter((file) => file.name.toLowerCase().endsWith('.zip'));
        if (zips.length < files.length) this.messageWarning('Chỉ nhận tệp .zip');
        const names = new Set(this.files.map((file) => file.name));
        this.files = [...this.files, ...zips.filter((file) => !names.has(file.name))];
    }

    // Theo dõi tác vụ qua SignalR; mất kết nối thì hỏi lại REST định kỳ; xong thì tải kết quả lần nộp
    private watchTask(taskId: number) {
        this._watchSubscription?.unsubscribe();
        const pushed$ = this._realtimeService.on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED).pipe(filter((event) => event.id === taskId));
        const polled$ = pollWhileDisconnected(this._realtimeStatus$).pipe(switchMap(() => this._backgroundTaskService.findById(taskId)));
        this._watchSubscription = merge(pushed$, polled$)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((value) => {
                const task = 'data' in value ? (this.isResponseSucceed(value, false) ? value.data : null) : value;
                if (!task) return;
                this.taskPercent = task.progress;
                this.taskText = task.progressText;
                if (task.status === BACKGROUND_TASK_STATUS.SUCCEEDED || task.status === BACKGROUND_TASK_STATUS.FAILED) {
                    this._watchSubscription?.unsubscribe();
                    this.loadResult();
                }
            });
        // Tác vụ có thể đã xong trước khi đăng ký nghe
        this._backgroundTaskService
            .findById(taskId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return;
                this.taskPercent = res.data.progress;
                this.taskText = res.data.progressText;
                if (res.data.status === BACKGROUND_TASK_STATUS.SUCCEEDED || res.data.status === BACKGROUND_TASK_STATUS.FAILED) {
                    this._watchSubscription?.unsubscribe();
                    this.loadResult();
                }
            });
    }

    private loadResult() {
        if (!this.accessionId || this.phase === PHASE.DONE) return;
        this._archiveImportService
            .findById(this.accessionId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.result = res.data;
                this.phase = PHASE.DONE;
            });
    }
}
