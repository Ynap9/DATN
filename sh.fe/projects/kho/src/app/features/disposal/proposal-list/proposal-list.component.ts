import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import {
    AppSelectComponent,
    BaseComponent,
    CellViewTypes,
    DataTable,
    IColumn,
    ITableEvent,
    PageHeader,
    SharedImports,
    TableEventTypes,
} from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IDisposalProposal } from '@/models/disposal-proposal.model';
import { DisposalProposalService } from '@/services/disposal-proposal.service';
import { findBadge } from '@/shared/constants/archive.constants';
import { DISPOSAL_PROPOSAL_PAGE_SIZE, DISPOSAL_PROPOSAL_STATUSES, disposalProposalUrl } from '@/shared/constants/disposal.constants';

const VIEW_ACTION = 'view';
const NOWRAP = 'white-space: nowrap';

type ProposalRow = IDisposalProposal & { itemCount: number; proposerName: string | null; date: string | null };

// Đề nghị hủy tài liệu (TT05 Đ50), mới nhất trước; chưa gửi thẩm định thì hiện người lập và ngày lập
@Component({
    selector: 'app-proposal-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    template: `
        <app-page-header title="Đề nghị hủy" [breadcrumbs]="breadcrumbs" />

        <div class="mb-4 flex flex-wrap items-center gap-3">
            <app-select
                class="w-full sm:w-48"
                placeholder="Mọi trạng thái"
                [formControl]="status"
                [options]="statuses"
                optionLabel="label"
                optionValue="value"
                [showClear]="true"
                (onChange)="search()"
            />
            <input pInputText class="w-full sm:w-72" placeholder="Tìm theo mã, số quyết định" [formControl]="keyword" />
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
export class ProposalListComponent extends BaseComponent {
    private readonly _proposalService = inject(DisposalProposalService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly breadcrumbs: MenuItem[] = [{ label: 'Hủy tài liệu' }, { label: 'Đề nghị hủy' }];
    readonly statuses = DISPOSAL_PROPOSAL_STATUSES;
    readonly columns: IColumn<ProposalRow>[] = [
        { header: 'Mã', field: 'code', clickable: true, cellStyle: `font-weight: 600; ${NOWRAP}` },
        { header: 'Danh mục năm', field: 'listYear' },
        { header: 'Số dòng', field: 'itemCount' },
        { header: 'Người đề nghị', field: 'proposerName' },
        { header: 'Ngày', field: 'date', cellViewType: CellViewTypes.DATE },
        {
            header: 'Trạng thái',
            field: 'status',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => findBadge(DISPOSAL_PROPOSAL_STATUSES, row.status),
        },
        { header: 'Quyết định', field: 'decisionNo' },
        {
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 90px; text-align: center',
            actions: [{ type: VIEW_ACTION, label: 'Xem đề nghị', icon: 'pi pi-eye' }],
        },
    ];

    status = new FormControl<number | null>(null);
    keyword = new FormControl('', { nonNullable: true });
    rows: ProposalRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = DISPOSAL_PROPOSAL_PAGE_SIZE;
    override totalRecords = 0;

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    search() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.load();
    }

    load() {
        this.loading = true;
        this._proposalService
            .findPaging({
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
                keyword: this.keyword.value.trim(),
                ...(this.status.value ? { status: this.status.value } : {}),
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((proposal) => ({
                    ...proposal,
                    itemCount: proposal.dossierItemCount + proposal.documentItemCount,
                    proposerName: proposal.proposedByName ?? proposal.createdByName,
                    date: proposal.proposedDate ?? proposal.createdDate,
                }));
                this.totalRecords = res.data.totalItems;
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onAction(event: ITableEvent<ProposalRow>) {
        if (event.row && (event.type === VIEW_ACTION || event.type === TableEventTypes.CELL_CLICK))
            this.router.navigateByUrl(disposalProposalUrl(event.row.id));
    }
}
