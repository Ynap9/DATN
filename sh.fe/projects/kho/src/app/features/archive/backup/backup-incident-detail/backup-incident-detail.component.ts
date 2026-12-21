import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { BaseComponent, DataTable, IColumn, PageHeader, SharedImports, StatusBadge, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { ProgressBarModule } from 'primeng/progressbar';
import { filter, Subscription, timer } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { IBackgroundTaskUpdatedEvent } from '@/models/background-task.model';
import { IBackupIncident, IBackupRestoreDossier, IBackupRestoreFile, IBackupRun } from '@/models/backup.model';
import { BackupService } from '@/services/backup.service';
import { SharedService } from '@/services/shared.service';
import { findBadge } from '@/shared/constants/archive.constants';
import {
    ARCHIVE_BACKUP_URL,
    BACKUP_FILE_RESULT,
    BACKUP_INCIDENT_STATUS,
    BACKUP_INCIDENT_STATUSES,
    BACKUP_PAGE_SIZE,
    BACKUP_POLL_MS,
    backupRunUrl,
} from '@/shared/constants/backup.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { REALTIME_EVENT } from '@/shared/constants/realtime.constants';
import { BackupDatabaseDialogComponent } from '../backup-database-dialog/backup-database-dialog.component';
import { BackupIncidentFormDialogComponent } from '../backup-incident-form-dialog/backup-incident-form-dialog.component';
import { BackupIncidentReportDialogComponent } from '../backup-incident-report-dialog/backup-incident-report-dialog.component';
import { BackupRestoreDialogComponent } from '../backup-restore-dialog/backup-restore-dialog.component';

const DATE_TIME_FORMAT = 'DD/MM/YYYY HH:mm';

// Một sự cố (TT05 Đ31): thông tin, phục hồi tệp có tiến độ từng hồ sơ, phục hồi CSDL ghi lại từ ngoài hệ thống, biên bản PL VII mẫu 04.
// Phục hồi cả lượt có quá nhiều tệp nên lúc chạy chỉ có tiến độ chung
@Component({
    selector: 'app-backup-incident-detail',
    imports: [SharedImports, PageHeader, StatusBadge, DataTable, ProgressBarModule, RouterLink],
    templateUrl: './backup-incident-detail.component.html',
})
export class BackupIncidentDetailComponent extends BaseComponent {
    private readonly _backupService = inject(BackupService);
    private readonly _sharedService = inject(SharedService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _destroyRef = inject(DestroyRef);
    private _pollSubscription?: Subscription;

    readonly incidentId = Number(this._activatedRoute.snapshot.paramMap.get('id'));
    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_BACKUP_UPDATE);
    readonly columns: IColumn<IBackupRestoreFile>[] = [
        { header: 'Tệp', field: 'objectKey', cellStyle: 'word-break: break-all' },
        { header: 'Kết quả', field: 'resultName', cellStyle: 'white-space: nowrap' },
    ];

    incident: IBackupIncident | null = null;
    databaseRun: IBackupRun | null = null;
    breadcrumbs: MenuItem[] = [];
    taskPercent: number | null = null;
    taskText: string | null = null;
    failedFiles: IBackupRestoreFile[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = BACKUP_PAGE_SIZE;

    override ngOnInit(): void {
        this._realtimeService
            .on<IBackgroundTaskUpdatedEvent>(REALTIME_EVENT.BACKGROUND_TASK_UPDATED)
            .pipe(
                filter((event) => !!this.incident?.backgroundTaskId && event.id === this.incident.backgroundTaskId),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((event) => {
                this.taskPercent = event.progress;
                this.taskText = event.progressText;
            });
        this.load();
    }

    get title() {
        return `Sự cố ${Utils.formatDateView(this.incident!.occurredDate, DATE_TIME_FORMAT)}`;
    }

    get badge() {
        return findBadge(BACKUP_INCIDENT_STATUSES, this.incident!.status);
    }

    get isRestoring() {
        return this.incident?.status === BACKUP_INCIDENT_STATUS.RESTORING;
    }

    get restoreRunUrl() {
        return backupRunUrl(this.incident!.restoreRunId!);
    }

    get databaseRunUrl() {
        return backupRunUrl(this.databaseRun!.id);
    }

    get shownFiles() {
        return this.failedFiles.slice((this.pageNumber - 1) * this.pageSize, this.pageNumber * this.pageSize);
    }

    percentOf(dossier: IBackupRestoreDossier) {
        return Math.round(((dossier.restoredCount + dossier.failedCount) * 100) / dossier.fileCount);
    }

    load() {
        this._pollSubscription?.unsubscribe();
        this._backupService
            .findIncident(this.incidentId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    if (!this.isResponseSucceed(res)) {
                        this.router.navigate([ARCHIVE_BACKUP_URL], { queryParams: { tab: 'incidents' } });
                        return;
                    }
                    this.incident = res.data;
                    this.breadcrumbs = [
                        { label: 'Bảo quản' },
                        { label: 'Sao lưu', routerLink: ARCHIVE_BACKUP_URL, queryParams: { tab: 'incidents' } },
                        { label: `Sự cố ${Utils.formatDateView(res.data.occurredDate)}` },
                    ];
                    if (this.isRestoring) {
                        this.failedFiles = [];
                        this.pollIfRunning();
                        return;
                    }
                    this.taskPercent = null;
                    this.taskText = null;
                    this.failedFiles = (res.data.restoreFiles ?? []).filter((file) => file.result !== BACKUP_FILE_RESULT.OK);
                    this.pageNumber = this.START_PAGE_NUMBER;
                    if (this.canUpdate) this.loadSuggestedRun();
                },
                error: () => this.pollIfRunning(),
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
    }

    openEdit() {
        this._dialogService
            .open(BackupIncidentFormDialogComponent, {
                header: 'Sửa sự cố',
                width: '40rem',
                modal: true,
                closable: true,
                data: { incident: this.incident },
            })
            ?.onClose.subscribe((id) => id && this.load());
    }

    openRestore() {
        this._dialogService
            .open(BackupRestoreDialogComponent, {
                header: 'Phục hồi tệp',
                width: '46rem',
                modal: true,
                closable: true,
                data: { incident: this.incident },
            })
            ?.onClose.subscribe((started) => started && this.load());
    }

    openReport() {
        this._dialogService
            .open(BackupIncidentReportDialogComponent, {
                header: 'Biên bản sự cố',
                width: '38rem',
                modal: true,
                closable: true,
                data: { incident: this.incident, canUpdate: this.canUpdate },
            })
            ?.onClose.subscribe((saved) => saved && this.load());
    }

    openDatabase() {
        this._dialogService
            .open(BackupDatabaseDialogComponent, {
                header: 'Kết quả phục hồi cơ sở dữ liệu',
                width: '34rem',
                modal: true,
                closable: true,
                data: { incident: this.incident },
            })
            ?.onClose.subscribe((saved) => saved && this.load());
    }

    // Lần hỏi lại lỗi mạng vẫn hẹn tiếp để màn không đứng im khi việc đang chạy
    private pollIfRunning() {
        if (!this.isRestoring) return;
        this._pollSubscription = timer(BACKUP_POLL_MS)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.load());
    }

    private loadSuggestedRun() {
        this._backupService
            .suggestRestoreRun(this.incidentId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.databaseRun = res.data ?? null;
            });
    }
}
