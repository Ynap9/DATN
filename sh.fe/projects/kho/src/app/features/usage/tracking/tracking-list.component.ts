import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppCalendarComponent, AppSelectComponent, BadgeTone, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize, merge, skip, startWith, Subscription } from 'rxjs';
import { IFindPagingTracking, ITracking } from '@/models/tracking.model';
import { TrackingService } from '@/services/tracking.service';
import { findBadge } from '@/shared/constants/archive.constants';
import { REGISTRATION_STATUSES, REGISTRATION_URL } from '@/shared/constants/submission.constants';
import {
    READER_STATUSES,
    REQUEST_OPEN_STATUSES,
    REQUEST_STATUSES,
    TRACKING_DUE_STATE,
    TRACKING_DUE_STATES,
    TRACKING_REQUEST_TYPES,
    TRACKING_TYPE,
    TRACKING_TYPES,
    USAGE_PAGE_SIZE,
    USAGE_READER_URL,
    USAGE_REQUEST_URL,
} from '@/shared/constants/usage.constants';
import { TrackingSenderCellComponent } from './tracking-sender-cell.component';

const SEARCH_DEBOUNCE_MS = 400;
const NOWRAP = 'white-space: nowrap';

function onRealChange<T>(control: FormControl<T>) {
    return control.valueChanges.pipe(startWith(control.value), distinctUntilChanged(), skip(1));
}

function remainingBadge(row: ITracking): { label: string; tone: BadgeTone } {
    if (row.dueState === TRACKING_DUE_STATE.OVERDUE) return { label: `Quá ${-row.remainingDays} ngày`, tone: 'red' };
    if (row.dueState === TRACKING_DUE_STATE.TODAY) return { label: 'Đến hạn hôm nay', tone: 'amber' };
    return { label: `Còn ${row.remainingDays} ngày`, tone: 'green' };
}

function statusBadge(row: ITracking): { label: string; tone: BadgeTone } {
    const options = TRACKING_REQUEST_TYPES.includes(row.type) ? REQUEST_STATUSES : row.type === TRACKING_TYPE.READER ? READER_STATUSES : REGISTRATION_STATUSES;
    return { label: row.statusName, tone: findBadge(options, row.status).tone };
}

// Mọi việc đang chờ xử lý (đăng ký nộp, độc giả, phiếu); BE chỉ trả loại việc người xem có quyền xem màn gốc, quá hạn lên đầu
@Component({
    selector: 'app-tracking-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent, AppCalendarComponent],
    templateUrl: './tracking-list.component.html',
})
export class TrackingListComponent extends BaseComponent {
    private readonly _trackingService = inject(TrackingService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Theo dõi hạn' }];
    readonly types = TRACKING_TYPES;
    readonly dueStates = TRACKING_DUE_STATES;
    // Chỉ phiếu yêu cầu có hơn một trạng thái đang chờ; các loại khác mỗi loại một trạng thái
    readonly requestStatuses = REQUEST_STATUSES.filter((s) => REQUEST_OPEN_STATUSES.includes(s.value));

    keyword = new FormControl('', { nonNullable: true });
    type = new FormControl<number | null>(null);
    status = new FormControl<number | null>({ value: null, disabled: true });
    dueState = new FormControl<number | null>(null);
    fromDate = new FormControl<string | null>(null);
    toDate = new FormControl<string | null>(null);
    rows: ITracking[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = USAGE_PAGE_SIZE;
    override totalRecords = 0;

    readonly columns: IColumn<ITracking>[] = [
        { header: 'Loại', field: 'typeName', clickable: true, cellStyle: NOWRAP },
        { header: 'Mã', field: 'code', cellStyle: 'white-space: nowrap; font-weight: 600' },
        { header: 'Người gửi / cơ quan', field: 'senderName', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: TrackingSenderCellComponent },
        { header: 'Trạng thái', field: 'status', cellViewType: CellViewTypes.BADGE, badge: statusBadge },
        { header: 'Đang chờ', field: 'stepName', cellStyle: NOWRAP },
        { header: 'Hạn', field: 'deadline', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy', headerContainerStyle: 'width: 110px' },
        { header: 'Còn / quá (ngày làm việc)', field: 'remainingDays', cellViewType: CellViewTypes.BADGE, badge: remainingBadge, headerContainerStyle: 'width: 190px' },
    ];

    override ngOnInit(): void {
        this.type.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((type) => {
            const isRequest = type !== null && TRACKING_REQUEST_TYPES.includes(type);
            if (isRequest) this.status.enable({ emitEvent: false });
            else {
                this.status.setValue(null, { emitEvent: false });
                this.status.disable({ emitEvent: false });
            }
        });
        merge(onRealChange(this.type), onRealChange(this.status), onRealChange(this.dueState), onRealChange(this.fromDate), onRealChange(this.toDate))
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.keyword.valueChanges
            .pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    load() {
        const query: IFindPagingTracking = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        const keyword = this.keyword.value.trim();
        if (keyword) query.keyword = keyword;
        if (this.type.value) query.type = this.type.value;
        if (this.status.value) query.status = this.status.value;
        if (this.dueState.value) query.dueState = this.dueState.value;
        if (this.fromDate.value) query.fromDate = this.fromDate.value;
        if (this.toDate.value) query.toDate = this.toDate.value;

        // Huỷ lượt nạp đang chạy: lượt cũ trả về sau không được đè kết quả lọc mới
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._trackingService
            .findPaging(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items;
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

    onAction(event: ITableEvent<ITracking>) {
        if (event.type !== TableEventTypes.CELL_CLICK) return;
        const row = event.row!;
        const baseUrl = TRACKING_REQUEST_TYPES.includes(row.type) ? USAGE_REQUEST_URL : row.type === TRACKING_TYPE.READER ? USAGE_READER_URL : REGISTRATION_URL;
        this.router.navigate([baseUrl, row.refId]);
    }
}
