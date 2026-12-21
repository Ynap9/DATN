import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize, Subscription } from 'rxjs';
import { IFindPagingMyUsageRequest, IUsageRequest } from '@/models/usage-request.model';
import { UsageCartService } from '@/services/usage-cart.service';
import { UsageRequestService } from '@/services/usage-request.service';
import { findBadge } from '@/shared/constants/archive.constants';
import { REQUEST_KIND, REQUEST_STATUSES, USAGE_MY_REQUEST_NEW_PATH, USAGE_MY_REQUEST_URL, USAGE_PAGE_SIZE, USAGE_SEARCH_URL } from '@/shared/constants/usage.constants';
import { UsageCartPanelComponent } from '../shared/usage-cart-panel.component';

const SEARCH_DEBOUNCE_MS = 400;
const NOWRAP = 'white-space: nowrap';

type MyRequestRow = IUsageRequest & { itemText: string };

// Phiếu của độc giả: theo dõi trạng thái (NĐ 113 Đ19.1), mở chi tiết để đọc / tải bản cấp
@Component({
    selector: 'app-my-request-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent, UsageCartPanelComponent],
    templateUrl: './my-request-list.component.html',
})
export class MyRequestListComponent extends BaseComponent {
    private readonly _usageRequestService = inject(UsageRequestService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;
    readonly cartService = inject(UsageCartService);

    readonly breadcrumbs: MenuItem[] = [{ label: 'Khai thác' }, { label: 'Phiếu của tôi' }];
    readonly statuses = REQUEST_STATUSES;

    keyword = new FormControl('', { nonNullable: true });
    status = new FormControl<number | null>(null);
    rows: MyRequestRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = USAGE_PAGE_SIZE;
    override totalRecords = 0;
    cartVisible = false;

    readonly columns: IColumn<MyRequestRow>[] = [
        { header: 'Mã phiếu', field: 'code', clickable: true, cellStyle: 'font-weight: 600; ' + NOWRAP },
        { header: 'Loại', field: 'kindName', cellStyle: NOWRAP },
        { header: 'Số dòng', field: 'itemText', headerContainerStyle: 'width: 90px; text-align: right', cellStyle: 'text-align: right' },
        { header: 'Trạng thái', field: 'status', cellViewType: CellViewTypes.BADGE, badge: (row) => findBadge(REQUEST_STATUSES, row.status) },
        { header: 'Ngày gửi', field: 'receivedDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy', headerContainerStyle: 'width: 120px' },
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    load() {
        const query: IFindPagingMyUsageRequest = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        const keyword = this.keyword.value.trim();
        if (keyword) query.keyword = keyword;
        if (this.status.value) query.status = this.status.value;

        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._usageRequestService
            .findMyPaging(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((item) => ({ ...item, itemText: item.itemCount ? String(item.itemCount) : '—' }));
                this.totalRecords = res.data.totalItems;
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

    onAction(event: ITableEvent<MyRequestRow>) {
        if (event.type === TableEventTypes.CELL_CLICK) this.router.navigate([USAGE_MY_REQUEST_URL, event.row!.id]);
    }

    openSearch() {
        this.router.navigateByUrl(USAGE_SEARCH_URL);
    }

    createInfoRequest() {
        this.router.navigate([USAGE_MY_REQUEST_URL, USAGE_MY_REQUEST_NEW_PATH], { queryParams: { kind: REQUEST_KIND.INFO } });
    }
}
