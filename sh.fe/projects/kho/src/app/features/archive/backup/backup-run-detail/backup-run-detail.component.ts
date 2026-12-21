import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { BaseComponent, CellViewTypes, DataTable, IColumn, PageHeader, SharedImports, StatusBadge, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { ProgressBarModule } from 'primeng/progressbar';
import { filter, finalize, Subscription, timer } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { IBackupRun, IBackupRunFileError } from '@/models/backup.model';
import { BackupService } from '@/services/backup.service';
import { SharedService } from '@/services/shared.service';
import {
    ARCHIVE_BACKUP_URL,
    BACKUP_PAGE_SIZE,
    BACKUP_POLL_MS,
    BACKUP_RUN_STATUS,
    backupRunBadge,
    backupRunUrl,
} from '@/shared/constants/backup.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { REALTIME_EVENT } from '@/shared/constants/realtime.constants';
import { formatFileSize } from '@/shared/utils/file-size';
import { BackupRunReportDialogComponent } from '../backup-run-report-dialog/backup-run-report-dialog.component';

const DATE_TIME_FORMAT = 'DD/MM/YYYY HH:mm';

type FileErrorRow = IBackupRunFileError & { primaryText: string; secondaryText: string };

// Một lượt sao lưu: số liệu, bản CSDL, tệp lỗi trên bộ thứ hai (Đ30.3d), biên bản PL VII mẫu 03. Lượt Đang chạy hỏi lại định kỳ, phần trăm
// lấy từ SignalR nếu lượt chạy bằng tác vụ nền (lượt của job không có)
@Component({
    selector: 'app-backup-run-detail',
    imports: [SharedImports, PageHeader, StatusBadge, DataTable, ProgressBarModule, RouterLink],
    templateUrl: './backup-run-detail.component.html',
})
export class BackupRunDetailComponent extends BaseComponent {
    private readonly _backupService = inject(BackupService);
    private readonly _sharedService = inject(SharedService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _destroyRef = inject(DestroyRef);
    private _pollSubscription?: Subscription;
    private _runId = 0;

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_BACKUP_UPDATE);
    readonly runStatus = BACKUP_RUN_STATUS;
    readonly columns: IColumn<FileErrorRow>[] = [
        { header: 'Tệp', field: 'objectKey', cellStyle: 'word-break: break-all' },
        { header: 'Dung lượng bộ chính', field: 'primaryText', cellStyle: 'white-space: nowrap' },
        { header: 'Bộ thứ hai', field: 'secondaryText', cellStyle: 'white-space: nowrap' },
        { header: 'Kết quả', field: 'kindName', cellViewType: CellViewTypes.BADGE, badge: (row) => ({ label: row.kindName, tone: 'red' }) },
    ];

    run: IBackupRun | null = null;
    breadcrumbs: MenuItem[] = [];
    taskPercent: number | null = null;
    taskText: string | null = null;
    downloadingDatabase = false;

    fileErrors: FileErrorRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = BACKUP_PAGE_SIZE;
    errorTotal = 0;

    override ngOnInit(): void {
        // Link Lượt nền mở lượt khác trên cùng màn
        this._activatedRoute.paramMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => {
            this._runId = Number(params.get('id'));
            this.run = null;
            this.fileErrors = [];
            this.errorTotal = 0;
            this.taskPercent = null;
            this.taskText = null;
            this.pageNumber = this.START_PAGE_NUMBER;
            this.load();
        });
        this._realtimeService
            .on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED)
            .pipe(
                filter((event) => !!this.run?.backgroundTaskId && event.id === this.run.backgroundTaskId),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((event) => {
                this.taskPercent = event.progress;
                this.taskText = event.progressText;
            });
    }

    get title() {
        return `Lượt ${this.run!.kindName.toLowerCase()} ${Utils.formatDateView(this.run!.startedDate, DATE_TIME_FORMAT)}`;
    }

    get badge() {
        return backupRunBadge(this.run!);
    }

    get timeText() {
        const started = Utils.formatDateView(this.run!.startedDate, DATE_TIME_FORMAT);
        return this.run!.finishedDate ? `${started} – ${Utils.formatDateView(this.run!.finishedDate, DATE_TIME_FORMAT)}` : started;
    }

    get mediumText() {
        return [this.run!.storageMediumCode, this.run!.bucket && `bucket ${this.run!.bucket}`].filter(Boolean).join(' · ') || '—';
    }

    get filesSize() {
        return formatFileSize(this.run!.totalBytes);
    }

    get databaseText() {
        const run = this.run!;
        if (!run.databaseFileName) return '—';
        const verified =
            run.databaseVerified === null || run.databaseVerified === undefined
                ? null
                : `kiểm VERIFYONLY ${run.databaseVerified ? 'đạt' : 'không đạt'}`;
        return [run.databaseFileName, run.databaseBytes ? formatFileSize(run.databaseBytes) : null, verified].filter(Boolean).join(' · ');
    }

    // Đã có bảng tệp lỗi thì chỉ nêu số tệp; lượt đã dọn không còn bảng nên hiện nguyên ghi chú kiểm
    get errorText() {
        const run = this.run!;
        if (run.errorText) return run.errorText;
        return this.errorTotal && run.databaseVerified
            ? `${this.errorTotal.toLocaleString('vi-VN')} tệp thiếu hoặc lệch dung lượng trên bộ thứ hai`
            : run.checkNote;
    }

    get baseRunUrl() {
        return backupRunUrl(this.run!.baseRunId!);
    }

    load() {
        const runId = this._runId;
        this._pollSubscription?.unsubscribe();
        this._backupService
            .findRun(runId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    if (runId !== this._runId) return;
                    if (!this.isResponseSucceed(res)) {
                        this.router.navigateByUrl(ARCHIVE_BACKUP_URL);
                        return;
                    }
                    this.run = res.data;
                    this.breadcrumbs = [
                        { label: 'Bảo quản' },
                        { label: 'Sao lưu', routerLink: ARCHIVE_BACKUP_URL },
                        { label: Utils.formatDateView(res.data.startedDate, DATE_TIME_FORMAT) },
                    ];
                    this.pollIfRunning();
                    if (res.data.status === BACKUP_RUN_STATUS.NOT_PASSED && !res.data.purgedDate) this.loadErrors();
                },
                error: () => this.pollIfRunning(),
            });
    }

    loadErrors() {
        const runId = this._runId;
        this.loading = true;
        this._backupService
            .findRunFileErrors(runId, { pageNumber: this.pageNumber, pageSize: this.pageSize })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (runId !== this._runId || !this.isResponseSucceed(res)) return;
                this.fileErrors = res.data.items.map((item) => ({
                    ...item,
                    primaryText: formatFileSize(item.primarySize),
                    secondaryText:
                        item.secondarySize === null || item.secondarySize === undefined ? 'Không có' : formatFileSize(item.secondarySize),
                }));
                this.errorTotal = res.data.totalItems;
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.loadErrors();
    }

    openReport() {
        this._dialogService
            .open(BackupRunReportDialogComponent, {
                header: 'Biên bản sao lưu',
                width: '38rem',
                modal: true,
                closable: true,
                data: { run: this.run, canUpdate: this.canUpdate },
            })
            ?.onClose.subscribe((saved) => saved && this.load());
    }

    downloadDatabase() {
        this.downloadingDatabase = true;
        this._backupService
            .findDatabaseFileUrl(this._runId)
            .pipe(
                finalize(() => (this.downloadingDatabase = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) window.location.assign(res.data.url);
            });
    }

    // Lần hỏi lại lỗi mạng vẫn hẹn tiếp để màn không đứng im khi việc đang chạy
    private pollIfRunning() {
        if (!(this.run?.status === BACKUP_RUN_STATUS.RUNNING)) return;
        this._pollSubscription = timer(BACKUP_POLL_MS)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.load());
    }
}
