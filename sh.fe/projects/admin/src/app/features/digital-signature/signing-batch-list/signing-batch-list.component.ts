import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { ShCalendarComponent, ShSelectComponent } from '@sh/ui';
import { MenuItem } from 'primeng/api';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize, merge } from 'rxjs';
import { IFindPagingSigningBatch, IListSigningBatch } from '@/models/signing-batch.model';
import { SharedService } from '@/services/shared.service';
import { SigningBatchService } from '@/services/signing-batch.service';
import { UserService } from '@/services/user.service';
import { BaseComponent } from '@/shared/base/base.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { PageHeader } from '@/shared/components/page-header/page-header.component';
import { AuthConstants } from '@/shared/constants/auth.constants';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import { getSigningBatchStatusBadge, SIGNING_BATCH_DELETABLE_STATUSES, SIGNING_BATCH_STATUSES } from '@/shared/constants/digital-signature.constants';
import { SharedImports } from '@/shared/import.shared';
import { IColumn, ITableEvent } from '@/shared/models/data-table.models';
import { SigningBatchDetailComponent } from './signing-batch-detail.component';

const CENTER = 'text-align: center';

const BATCH_ACTIONS = {
    VIEW: 'view',
    DELETE: 'delete',
} as const;

type SigningBatchRow = IListSigningBatch & { progress: string };

@Component({
    selector: 'app-signing-batch-list',
    imports: [SharedImports, DataTable, PageHeader, ShSelectComponent, ShCalendarComponent, IconFieldModule, InputIconModule],
    templateUrl: './signing-batch-list.component.html',
})
export class SigningBatchListComponent extends BaseComponent {
    private readonly _batchService = inject(SigningBatchService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _sharedService = inject(SharedService);
    private readonly _userService = inject(UserService);

    readonly breadcrumbs: MenuItem[] = [{ label: 'Ký số' }, { label: 'Lịch sử lô ký' }];
    readonly statusOptions = SIGNING_BATCH_STATUSES.map((status) => ({ label: status.label, value: status.value }));
    readonly keyword = new FormControl('', { nonNullable: true });
    readonly status = new FormControl<number | null>(null);
    readonly fromDate = new FormControl<string | null>(null);
    readonly toDate = new FormControl<string | null>(null);
    readonly createdBy = new FormControl<string | null>(null);
    // Người khác Admin bị BE ép về lô của mình nên không có ô Người tạo
    readonly isAdmin = this._sharedService.isSuperAdmin() || this._sharedService.roles.includes(AuthConstants.ADMIN_ROLE);
    creatorOptions: { label: string; value: string }[] = [];

    batches: SigningBatchRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 25;
    override totalRecords = 0;

    readonly columns: IColumn<SigningBatchRow>[] = [
        { header: 'Thư mục ký', field: 'signedFolderName', headerContainerStyle: 'text-align: left', cellStyle: 'text-align: left; min-width: 220px' },
        { header: 'Mẫu chữ ký', field: 'templateName', headerContainerStyle: CENTER, cellStyle: CENTER },
        { header: 'Trạng thái', cellViewType: CellViewTypes.BADGE, badge: (row) => getSigningBatchStatusBadge(row.status), headerContainerStyle: CENTER, cellStyle: CENTER },
        { header: 'Đã ký / Tổng', field: 'progress', headerContainerStyle: CENTER, cellStyle: `${CENTER}; white-space: nowrap` },
        { header: 'Người tạo', field: 'createdByName', headerContainerStyle: CENTER, cellStyle: `${CENTER}; white-space: nowrap` },
        { header: 'Tạo lúc', field: 'createdDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy HH:mm', headerContainerStyle: CENTER, cellStyle: `${CENTER}; white-space: nowrap` },
        {
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 100px; text-align: center',
            actions: [
                { type: BATCH_ACTIONS.VIEW, label: 'Xem chi tiết', icon: 'pi pi-eye' },
                { type: BATCH_ACTIONS.DELETE, label: 'Xóa', icon: 'pi pi-trash', severity: 'danger', visible: (row: IListSigningBatch) => SIGNING_BATCH_DELETABLE_STATUSES.includes(row.status) },
            ],
        },
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges.pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef)).subscribe(() => this.search());
        merge(this.status.valueChanges, this.fromDate.valueChanges, this.toDate.valueChanges, this.createdBy.valueChanges).pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.search());
        this.load();
        if (this.isAdmin) {
            this.loadCreators();
        }
    }

    load() {
        this.loading = true;
        const query: IFindPagingSigningBatch = { pageNumber: this.pageNumber, pageSize: this.pageSize, keyword: this.keyword.value };
        if (this.status.value !== null) query.status = this.status.value;
        if (this.fromDate.value) query.fromDate = this.fromDate.value;
        if (this.toDate.value) query.toDate = this.toDate.value;
        if (this.createdBy.value) query.createdBy = this.createdBy.value;
        this._batchService
            .findPaging(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.batches = res.data.items.map((batch) => ({
                        ...batch,
                        progress: batch.failedFiles ? `${batch.signedFiles} / ${batch.totalFiles} (lỗi ${batch.failedFiles})` : `${batch.signedFiles} / ${batch.totalFiles}`,
                    }));
                    this.totalRecords = res.data.totalItems;
                }
            });
    }

    private loadCreators() {
        this._userService
            .findPaging({ pageNumber: this.START_PAGE_NUMBER, pageSize: -1, keyword: '' })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, false)) return;
                this.creatorOptions = res.data.items.map((user) => ({ label: `${user.fullName} (${user.userName})`, value: user.id }));
            });
    }

    search() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.load();
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onAction(event: ITableEvent<IListSigningBatch>) {
        const batch = event.row!;
        if (event.type === BATCH_ACTIONS.VIEW) {
            this.openDetail(batch);
        } else if (event.type === BATCH_ACTIONS.DELETE) {
            this.confirmDeleteBatch(batch);
        }
    }

    private openDetail(batch: IListSigningBatch) {
        this._dialogService.open(SigningBatchDetailComponent, {
            header: `Lô ký “${batch.signedFolderName || '#' + batch.id}”`,
            width: '62rem',
            modal: true,
            closable: true,
            data: { batchId: batch.id },
        });
    }

    private confirmDeleteBatch(batch: IListSigningBatch) {
        this.confirmDelete({ header: 'Xóa lô ký', message: `Xóa lô “${batch.signedFolderName || '#' + batch.id}” cùng toàn bộ file nguồn và file đã ký? Không khôi phục được.` }, () => {
            this._batchService
                .delete(batch.id)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã xóa lô ký')) {
                        this.load();
                    }
                });
        });
    }
}
