import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import {
    AppCalendarComponent,
    AppSelectComponent,
    BaseComponent,
    CellViewTypes,
    DataTable,
    IColumn,
    ITableEvent,
    SharedImports,
    TableEventTypes,
} from '@app/ui';
import moment from 'moment';
import { PaginatorState } from 'primeng/paginator';
import { finalize, merge, Subscription, timer } from 'rxjs';
import { IBackupRun, IFindPagingBackupRun } from '@/models/backup.model';
import { BackupService } from '@/services/backup.service';
import {
    BACKUP_KINDS,
    BACKUP_PAGE_SIZE,
    BACKUP_POLL_MS,
    BACKUP_RESULT_FILTERS,
    BACKUP_RESULT_PURGED,
    BACKUP_RUN_STATUS,
    backupRunBadge,
    backupRunUrl,
} from '@/shared/constants/backup.constants';
import { formatFileSize } from '@/shared/utils/file-size';

const NOWRAP = 'white-space: nowrap';
const VIEW_ACTION = 'view';

type RunRow = IBackupRun & { dataText: string; durationText: string };

// Các lượt sao lưu, mới trước. Còn lượt Đang chạy thì tự tải lại tới khi xong
@Component({
    selector: 'app-backup-run-tab',
    imports: [SharedImports, DataTable, AppSelectComponent, AppCalendarComponent],
    template: `
        <div class="mb-4 flex flex-wrap items-center gap-3">
            <app-select
                class="w-full sm:w-52"
                placeholder="Mọi loại"
                [formControl]="kind"
                [options]="kinds"
                optionLabel="label"
                optionValue="value"
                [showClear]="true"
            />
            <app-select
                class="w-full sm:w-44"
                placeholder="Mọi kết quả"
                [formControl]="result"
                [options]="results"
                optionLabel="label"
                optionValue="value"
                [showClear]="true"
            />
            <app-calendar
                class="w-full sm:w-40"
                placeholder="Từ ngày"
                valueFormat="YYYY-MM-DD"
                [showClear]="true"
                [formControl]="fromDate"
            />
            <app-calendar
                class="w-full sm:w-40"
                placeholder="Đến ngày"
                valueFormat="YYYY-MM-DD"
                [showClear]="true"
                [formControl]="toDate"
            />
        </div>
        <app-data-table
            [columns]="columns"
            [data]="rows"
            [loading]="loading"
            [pageNumber]="pageNumber"
            [pageSize]="pageSize"
            [total]="totalRecords"
            [rowsPerPageOptions]="[20, 50, 100]"
            (pageChange)="onPageChange($event)"
            (action)="onAction($event)"
        />
    `,
})
export class BackupRunTabComponent extends BaseComponent {
    private readonly _backupService = inject(BackupService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;
    private _pollSubscription?: Subscription;

    readonly kinds = BACKUP_KINDS;
    readonly results = BACKUP_RESULT_FILTERS;
    readonly columns: IColumn<RunRow>[] = [
        {
            header: 'Bắt đầu',
            field: 'startedDate',
            cellViewType: CellViewTypes.DATE,
            dateFormat: 'dd/MM/yyyy HH:mm',
            clickable: true,
            cellStyle: NOWRAP,
        },
        { header: 'Loại', field: 'kindName', cellStyle: NOWRAP },
        { header: 'Người chạy', field: 'createdByName' },
        { header: 'Dữ liệu', field: 'dataText', cellStyle: NOWRAP },
        { header: 'Thời gian chạy', field: 'durationText', cellStyle: NOWRAP },
        { header: 'Kết quả', field: 'status', cellViewType: CellViewTypes.BADGE, badge: (row) => backupRunBadge(row) },
        { header: 'Phương tiện', field: 'storageMediumCode', cellStyle: NOWRAP },
        {
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 90px; text-align: center',
            actions: [{ type: VIEW_ACTION, label: 'Xem lượt', icon: 'pi pi-eye' }],
        },
    ];

    kind = new FormControl<number | null>(null);
    result = new FormControl<number | null>(null);
    fromDate = new FormControl<string | null>(null);
    toDate = new FormControl<string | null>(null);

    rows: RunRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = BACKUP_PAGE_SIZE;
    override totalRecords = 0;

    override ngOnInit(): void {
        merge(this.kind.valueChanges, this.result.valueChanges, this.fromDate.valueChanges, this.toDate.valueChanges)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => {
                this.pageNumber = this.START_PAGE_NUMBER;
                this.load();
            });
        this.load();
    }

    load(silent = false) {
        this._loadSubscription?.unsubscribe();
        this._pollSubscription?.unsubscribe();
        this.loading = !silent;
        this._loadSubscription = this._backupService
            .findRunPaging(this.query())
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: (res) => {
                    if (!this.isResponseSucceed(res)) return;
                    this.rows = res.data.items.map((run) => ({
                        ...run,
                        dataText: `${run.objectCount.toLocaleString('vi-VN')} tệp · ${formatFileSize(run.totalBytes + (run.databaseBytes ?? 0))}`,
                        durationText: this.durationText(run),
                    }));
                    this.totalRecords = res.data.totalItems;
                    this.pollIfRunning();
                },
                error: () => this.pollIfRunning(),
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onAction(event: ITableEvent<RunRow>) {
        if (event.row && (event.type === VIEW_ACTION || event.type === TableEventTypes.CELL_CLICK))
            this.router.navigateByUrl(backupRunUrl(event.row.id));
    }

    // Lần hỏi lại lỗi mạng vẫn hẹn tiếp để màn không đứng im khi việc đang chạy
    private pollIfRunning() {
        if (!this.rows.some((run) => run.status === BACKUP_RUN_STATUS.RUNNING)) return;
        this._pollSubscription = timer(BACKUP_POLL_MS)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.load(true));
    }

    private durationText(run: IBackupRun): string {
        if (!run.finishedDate) return '';
        const minutes = Math.round(moment(run.finishedDate).diff(run.startedDate, 'minutes', true));
        if (minutes < 1) return 'dưới 1 phút';
        return minutes < 60 ? `${minutes} phút` : `${Math.floor(minutes / 60)} giờ ${String(minutes % 60).padStart(2, '0')}`;
    }

    // Đạt và Đã dọn cùng trạng thái Đạt của BE, tách nhau bằng cờ purged
    private query(): IFindPagingBackupRun {
        const query: IFindPagingBackupRun = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        const result = this.result.value;
        if (this.kind.value) query.kind = this.kind.value;
        if (result === BACKUP_RESULT_PURGED || result === BACKUP_RUN_STATUS.PASSED) {
            query.status = BACKUP_RUN_STATUS.PASSED;
            query.purged = result === BACKUP_RESULT_PURGED;
        } else if (result) query.status = result;
        if (this.fromDate.value) query.fromDate = this.fromDate.value;
        if (this.toDate.value) query.toDate = this.toDate.value;
        return query;
    }
}
