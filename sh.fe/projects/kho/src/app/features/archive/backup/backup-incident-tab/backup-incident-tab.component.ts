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
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize, merge, Subscription } from 'rxjs';
import { IBackupIncident, IFindPagingBackupIncident } from '@/models/backup.model';
import { BackupService } from '@/services/backup.service';
import { SharedService } from '@/services/shared.service';
import { findBadge } from '@/shared/constants/archive.constants';
import { BACKUP_INCIDENT_STATUSES, BACKUP_PAGE_SIZE, backupIncidentUrl } from '@/shared/constants/backup.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { BackupIncidentFormDialogComponent } from '../backup-incident-form-dialog/backup-incident-form-dialog.component';

const SEARCH_DEBOUNCE_MS = 400;
const NOWRAP = 'white-space: nowrap';
const VIEW_ACTION = 'view';

type IncidentRow = IBackupIncident & { filesText: string };

// Các sự cố (TT05 Đ31), mới ghi trước; ghi xong mở chi tiết để phục hồi
@Component({
    selector: 'app-backup-incident-tab',
    imports: [SharedImports, DataTable, AppSelectComponent, AppCalendarComponent],
    template: `
        <div class="mb-4 flex flex-wrap items-center gap-3">
            <input pInputText class="w-full sm:w-64" placeholder="Tìm theo mô tả" [formControl]="keyword" />
            <app-select
                class="w-full sm:w-48"
                placeholder="Mọi trạng thái"
                [formControl]="status"
                [options]="statuses"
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
            @if (canUpdate) {
                <p-button class="ml-auto" icon="pi pi-plus" label="Ghi sự cố" [outlined]="true" (onClick)="openCreate()" />
            }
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
export class BackupIncidentTabComponent extends BaseComponent {
    private readonly _backupService = inject(BackupService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_BACKUP_UPDATE);
    readonly statuses = BACKUP_INCIDENT_STATUSES;
    readonly columns: IColumn<IncidentRow>[] = [
        {
            header: 'Thời điểm',
            field: 'occurredDate',
            cellViewType: CellViewTypes.DATE,
            dateFormat: 'dd/MM/yyyy HH:mm',
            clickable: true,
            cellStyle: NOWRAP,
        },
        { header: 'Nguyên nhân', field: 'causeTypeName', cellStyle: NOWRAP },
        { header: 'Mô tả', field: 'description' },
        { header: 'Phạm vi', field: 'scope' },
        { header: 'Tệp phục hồi', field: 'filesText', cellStyle: NOWRAP },
        {
            header: 'Trạng thái',
            field: 'status',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => findBadge(BACKUP_INCIDENT_STATUSES, row.status),
        },
        {
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 90px; text-align: center',
            actions: [{ type: VIEW_ACTION, label: 'Xem sự cố', icon: 'pi pi-eye' }],
        },
    ];

    keyword = new FormControl('', { nonNullable: true });
    status = new FormControl<number | null>(null);
    fromDate = new FormControl<string | null>(null);
    toDate = new FormControl<string | null>(null);
    rows: IncidentRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = BACKUP_PAGE_SIZE;
    override totalRecords = 0;

    override ngOnInit(): void {
        merge(
            this.keyword.valueChanges.pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged()),
            this.status.valueChanges,
            this.fromDate.valueChanges,
            this.toDate.valueChanges,
        )
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => {
                this.pageNumber = this.START_PAGE_NUMBER;
                this.load();
            });
        this.load();
    }

    load() {
        const query: IFindPagingBackupIncident = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        const keyword = this.keyword.value.trim();
        if (keyword) query.keyword = keyword;
        if (this.status.value) query.status = this.status.value;
        if (this.fromDate.value) query.fromDate = this.fromDate.value;
        if (this.toDate.value) query.toDate = this.toDate.value;
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._backupService
            .findIncidentPaging(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((item) => ({
                    ...item,
                    filesText: item.restoredDate
                        ? `${item.restoredFileCount} đạt${item.failedFileCount ? ` · ${item.failedFileCount} lỗi` : ''}`
                        : '',
                }));
                this.totalRecords = res.data.totalItems;
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onAction(event: ITableEvent<IncidentRow>) {
        if (event.row && (event.type === VIEW_ACTION || event.type === TableEventTypes.CELL_CLICK))
            this.router.navigateByUrl(backupIncidentUrl(event.row.id));
    }

    openCreate() {
        this._dialogService
            .open(BackupIncidentFormDialogComponent, { header: 'Ghi sự cố', width: '40rem', modal: true, closable: true, data: {} })
            ?.onClose.subscribe((id?: number) => id && this.router.navigateByUrl(backupIncidentUrl(id)));
    }
}
