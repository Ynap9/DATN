import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize, Subscription } from 'rxjs';
import { IFindPagingReceive, IViewReceiveRegistration } from '@/models/submission-receive.model';
import { SubmissionReceiveService } from '@/services/submission-receive.service';
import { RECEIVE_PAGE_SIZE, RECEIVE_STATUSES, RECEIVE_URL, REGISTRATION_STATUSES } from '@/shared/constants/submission.constants';
import { ReceiveDeadlineCellComponent } from './receive-deadline-cell.component';

const SEARCH_DEBOUNCE_MS = 400;
const RIGHT = 'text-align: right';
const NOWRAP = 'white-space: nowrap';

type ReceiveRow = IViewReceiveRegistration & { submissionNoText: string };

// Danh sách Tiếp nhận: đăng ký từ Chờ tiếp nhận trở đi, hạn phê duyệt đỏ khi quá
@Component({
    selector: 'app-receive-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    templateUrl: './receive-list.component.html',
})
export class ReceiveListComponent extends BaseComponent {
    private readonly _receiveService = inject(SubmissionReceiveService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Thu nộp' }, { label: 'Tiếp nhận' }];
    readonly statuses = RECEIVE_STATUSES;

    keyword = new FormControl('', { nonNullable: true });
    status = new FormControl<number | null>(null);
    rows: ReceiveRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = RECEIVE_PAGE_SIZE;
    override totalRecords = 0;

    readonly columns: IColumn<ReceiveRow>[] = [
        { header: 'Mã yêu cầu', field: 'code', clickable: true, cellStyle: 'font-weight: 600; ' + NOWRAP },
        { header: 'Cơ quan nộp', field: 'agencyName' },
        { header: 'Lần nộp', field: 'submissionNoText', headerContainerStyle: 'width: 90px', cellStyle: NOWRAP },
        { header: 'Hồ sơ đã nộp', field: 'dossierCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        {
            header: 'Trạng thái',
            field: 'status',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => {
                const status = REGISTRATION_STATUSES.find((item) => item.value === row.status);
                return { label: status?.label ?? row.statusName, tone: status?.tone ?? 'gray' };
            },
        },
        {
            header: 'Hạn phê duyệt',
            field: 'approvalDeadline',
            cellViewType: CellViewTypes.CUSTOM_COMP,
            customComponent: ReceiveDeadlineCellComponent,
            headerContainerStyle: 'width: 130px',
        },
        { header: 'Đủ gói ngày', field: 'completedDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy', headerContainerStyle: 'width: 120px' },
    ];

    override ngOnInit(): void {
        const status = Number(this._activatedRoute.snapshot.queryParamMap.get('status'));
        if (RECEIVE_STATUSES.some((item) => item.value === status)) this.status.setValue(status);
        this.keyword.valueChanges
            .pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    load() {
        const query: IFindPagingReceive = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        const keyword = this.keyword.value.trim();
        if (keyword) query.keyword = keyword;
        if (this.status.value) query.status = this.status.value;

        // Huỷ lượt nạp đang chạy để kết quả cũ không đè bộ lọc mới
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._receiveService
            .findPaging(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.rows = res.data.items.map((item) => ({
                        ...item,
                        submissionNoText: item.submissionNo ? String(item.submissionNo).padStart(2, '0') : '—',
                    }));
                    this.totalRecords = res.data.totalItems;
                }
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

    onAction(event: ITableEvent<ReceiveRow>) {
        if (event.type === TableEventTypes.CELL_CLICK) {
            this.router.navigate([RECEIVE_URL, event.row!.id]);
        }
    }
}
