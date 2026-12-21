import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import moment from 'moment';
import { CheckboxModule } from 'primeng/checkbox';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { RadioButtonModule } from 'primeng/radiobutton';
import { debounceTime, distinctUntilChanged, finalize, forkJoin, merge, Subscription } from 'rxjs';
import { IArchiveDossier } from '@/models/archive-dossier.model';
import { IBackupIncident, IBackupRun } from '@/models/backup.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { BackupService } from '@/services/backup.service';
import { ARCHIVE_DOSSIER_STATUS, ARCHIVE_DOSSIER_STATUSES } from '@/shared/constants/archive.constants';
import { BACKUP_KIND, BACKUP_RUN_STATUS } from '@/shared/constants/backup.constants';

const SEARCH_DEBOUNCE_MS = 400;
const PAGE_SIZE = 20;
// Hồ sơ còn tệp trong kho; hồ sơ đã huỷ không phục hồi được
const RESTORABLE_STATUSES: readonly number[] = [ARCHIVE_DOSSIER_STATUS.ACTIVE, ARCHIVE_DOSSIER_STATUS.DISPOSAL_REVIEW];

// Chọn lượt (gợi ý lượt Đạt gần nhất trước sự cố, Đ31.4) và hồ sơ cần chép tệp từ bộ thứ hai về bộ chính. Đóng trả true khi đã bắt đầu
@Component({
    selector: 'app-backup-restore-dialog',
    imports: [SharedImports, AppSelectComponent, RadioButtonModule, CheckboxModule],
    templateUrl: './backup-restore-dialog.component.html',
})
export class BackupRestoreDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _backupService = inject(BackupService);
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _destroyRef = inject(DestroyRef);
    // Giữ nguyên khi bấm lại sau lỗi mạng để BE trả tác vụ cũ, không chạy hai lần
    private readonly _requestId = crypto.randomUUID();
    private _searchSubscription?: Subscription;

    readonly incident: IBackupIncident = inject(DynamicDialogConfig).data.incident;
    readonly incremental = BACKUP_KIND.INCREMENTAL;
    readonly statuses = ARCHIVE_DOSSIER_STATUSES.filter((status) => RESTORABLE_STATUSES.includes(status.value));

    runs: IBackupRun[] = [];
    suggestedId: number | null = null;
    runId: number | null = null;
    wholeRun = false;
    keyword = new FormControl('', { nonNullable: true });
    status = new FormControl<number>(ARCHIVE_DOSSIER_STATUS.ACTIVE, { nonNullable: true });
    dossiers: IArchiveDossier[] = [];
    dossierTotal = 0;
    searching = false;
    selected: IArchiveDossier[] = [];
    submitting = false;

    override ngOnInit(): void {
        this.loadRuns();
        merge(this.keyword.valueChanges.pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged()), this.status.valueChanges)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.searchDossiers());
        this.searchDossiers();
    }

    // Lọc theo ngày của API tính cả ngày xảy ra sự cố nên bỏ thêm các lượt chạy sau thời điểm đó
    private loadRuns() {
        this.loading = true;
        forkJoin([
            this._backupService.suggestRestoreRun(this.incident.id),
            this._backupService.findRunPaging({
                pageNumber: 1,
                pageSize: PAGE_SIZE,
                status: BACKUP_RUN_STATUS.PASSED,
                purged: false,
                toDate: moment(this.incident.occurredDate).format('YYYY-MM-DD'),
            }),
        ])
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(([suggested, paging]) => {
                if (!this.isResponseSucceed(suggested) || !this.isResponseSucceed(paging)) return;
                const others = paging.data.items.filter(
                    (run) => run.id !== suggested.data?.id && moment(run.startedDate).isBefore(this.incident.occurredDate),
                );
                this.runs = suggested.data ? [suggested.data, ...others] : [];
                this.suggestedId = suggested.data?.id ?? null;
                this.runId = this.suggestedId;
            });
    }

    searchDossiers() {
        const keyword = this.keyword.value.trim();
        this._searchSubscription?.unsubscribe();
        this.searching = true;
        this._searchSubscription = this._archiveDossierService
            .findPaging({ pageNumber: 1, pageSize: PAGE_SIZE, status: this.status.value, ...(keyword ? { keyword } : {}) })
            .pipe(
                finalize(() => (this.searching = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.dossiers = res.data.items;
                this.dossierTotal = res.data.totalItems;
            });
    }

    isSelected(dossier: IArchiveDossier) {
        return this.selected.some((item) => item.id === dossier.id);
    }

    toggle(dossier: IArchiveDossier) {
        this.selected = this.isSelected(dossier) ? this.selected.filter((item) => item.id !== dossier.id) : [...this.selected, dossier];
    }

    close() {
        this._ref.close(false);
    }

    submit() {
        this.submitting = true;
        this._backupService
            .restoreFiles(this.incident.id, {
                runId: this.runId!,
                dossierIds: this.wholeRun ? null : this.selected.map((dossier) => dossier.id),
                requestId: this._requestId,
            })
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã bắt đầu phục hồi tệp')) this._ref.close(true);
            });
    }
}
