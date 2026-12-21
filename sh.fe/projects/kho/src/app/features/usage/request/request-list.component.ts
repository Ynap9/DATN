import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IBaseResponsePaging, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { CheckboxModule } from 'primeng/checkbox';
import { PaginatorState } from 'primeng/paginator';
import { TabsModule } from 'primeng/tabs';
import { debounceTime, distinctUntilChanged, finalize, Observable, Subscription } from 'rxjs';
import { IFindPagingUsageRequest, IUsageRequest } from '@/models/usage-request.model';
import { SharedService } from '@/services/shared.service';
import { UsageRequestService } from '@/services/usage-request.service';
import { findBadge } from '@/shared/constants/archive.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { REQUEST_KIND, REQUEST_KINDS, REQUEST_STATUS, REQUEST_STATUSES, USAGE_PAGE_SIZE, USAGE_REQUEST_URL } from '@/shared/constants/usage.constants';
import { UsageDeadlineCellComponent } from '../shared/usage-deadline-cell.component';

const SEARCH_DEBOUNCE_MS = 400;
const NOWRAP = 'white-space: nowrap';

const TABS = {
    ALL: 'all',
    WAITING_APPROVAL: 'waitingApproval',
    RESULT_PENDING: 'resultPending',
    STATE: 'state',
} as const;

type RequestRow = IUsageRequest & { itemText: string; waitingText: string };

// Phiếu yêu cầu của viên chức: mọi phiếu đã gửi; Lãnh đạo có tab Chờ duyệt (đợt đã trình) và Chờ phê duyệt kết quả (phiếu cung cấp thông tin);
// cơ quan QLNN chỉ thấy tab Được trình (phiếu có dòng tài liệu có điều kiện đã trình)
@Component({
    selector: 'app-request-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent, TabsModule, CheckboxModule],
    templateUrl: './request-list.component.html',
})
export class RequestListComponent extends BaseComponent {
    private readonly _usageRequestService = inject(UsageRequestService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Khai thác' }, { label: 'Phiếu yêu cầu' }];
    readonly tabs = TABS;
    readonly kinds = REQUEST_KINDS;
    readonly statuses = REQUEST_STATUSES;
    readonly canViewAll = [
        PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW,
        PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE,
        PermissionConstants.FUNCTION_INFO_APPROVE,
    ].some((key) => this._sharedService.isGranted(key));
    readonly canApprove = this._sharedService.isGranted(PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE);
    readonly canApproveInfo = this._sharedService.isGranted(PermissionConstants.FUNCTION_INFO_APPROVE);
    readonly canStateApprove = this._sharedService.isGranted(PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE);

    activeTab: string = this.canViewAll ? TABS.ALL : TABS.STATE;
    keyword = new FormControl('', { nonNullable: true });
    status = new FormControl<number | null>(null);
    kind = new FormControl<number | null>(null);
    isOverdue = new FormControl(this._activatedRoute.snapshot.queryParamMap.get('overdue') === 'true', { nonNullable: true });
    statePending = new FormControl(true, { nonNullable: true });
    rows: RequestRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = USAGE_PAGE_SIZE;
    override totalRecords = 0;

    readonly columns: IColumn<RequestRow>[] = [
        { header: 'Mã phiếu', field: 'code', clickable: true, cellStyle: 'font-weight: 600; ' + NOWRAP },
        { header: 'Loại', field: 'kindName', cellStyle: NOWRAP },
        { header: 'Độc giả', field: 'readerName' },
        { header: 'Hồ sơ', field: 'itemText', headerContainerStyle: 'width: 80px; text-align: right', cellStyle: 'text-align: right' },
        { header: 'Trạng thái', field: 'status', cellViewType: CellViewTypes.BADGE, badge: (row) => findBadge(REQUEST_STATUSES, row.status) },
        { header: 'Đang chờ', field: 'waitingText', cellStyle: NOWRAP },
        { header: 'Hạn trả lời', field: 'deadline', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: UsageDeadlineCellComponent, headerContainerStyle: 'width: 120px' },
        { header: 'Ngày gửi', field: 'receivedDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy', headerContainerStyle: 'width: 120px' },
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    onTabChange(tab: string | number | undefined) {
        this.activeTab = String(tab);
        this.search();
    }

    load() {
        let request: Observable<IBaseResponsePaging<IUsageRequest>>;
        const keyword = this.keyword.value.trim();
        if (this.activeTab === TABS.STATE) {
            request = this._usageRequestService.findStatePaging({
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
                ...(keyword ? { keyword } : {}),
                ...(this.statePending.value ? { pending: true } : {}),
            });
        } else {
            const query: IFindPagingUsageRequest = { pageNumber: this.pageNumber, pageSize: this.pageSize };
            if (keyword) query.keyword = keyword;
            if (this.activeTab === TABS.WAITING_APPROVAL) query.waitingApproval = true;
            if (this.activeTab === TABS.RESULT_PENDING) {
                query.kind = REQUEST_KIND.INFO;
                query.status = REQUEST_STATUS.RESULT_PENDING;
            }
            if (this.activeTab === TABS.ALL) {
                if (this.status.value) query.status = this.status.value;
                if (this.kind.value) query.kind = this.kind.value;
                if (this.isOverdue.value) query.isOverdue = true;
            }
            request = this._usageRequestService.findPaging(query);
        }

        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = request
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((item) => ({
                    ...item,
                    itemText: item.itemCount ? String(item.itemCount) : '—',
                    waitingText: [item.pendingBatchNo ? `Chờ duyệt đợt ${item.pendingBatchNo}` : '', item.atStateCount ? `${item.atStateCount} chờ QLNN` : '']
                        .filter(Boolean)
                        .join(' · '),
                }));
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

    onAction(event: ITableEvent<RequestRow>) {
        if (event.type === TableEventTypes.CELL_CLICK) this.router.navigate([USAGE_REQUEST_URL, event.row!.id]);
    }
}
