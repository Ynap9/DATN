import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize, Subscription } from 'rxjs';
import { IFindPagingApproval, IViewApprovalRegistration } from '@/models/submission-approval.model';
import { SubmissionApprovalService } from '@/services/submission-approval.service';
import { findBadge } from '@/shared/constants/archive.constants';
import {
    APPROVAL_PAGE_SIZE,
    APPROVAL_STATUSES,
    APPROVAL_URL,
    REGISTRATION_STATUS,
    REGISTRATION_STATUSES,
    REGISTRATION_YEAR_FROM,
} from '@/shared/constants/submission.constants';
import { ReceiveDeadlineCellComponent } from '../receive-list/receive-deadline-cell.component';

const SEARCH_DEBOUNCE_MS = 400;
const RIGHT = 'text-align: right';
const NOWRAP = 'white-space: nowrap';

type ApprovalRow = IViewApprovalRegistration & { submissionNoText: string; resultText: string };

// Danh sách Phê duyệt thu nộp (TT05 Đ25): mặc định Đã trình, hạn 60 ngày đỏ khi quá; đã duyệt thì không còn hạn
@Component({
    selector: 'app-approval-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    templateUrl: './approval-list.component.html',
})
export class ApprovalListComponent extends BaseComponent {
    private readonly _approvalService = inject(SubmissionApprovalService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Thu nộp' }, { label: 'Phê duyệt' }];
    readonly statuses = APPROVAL_STATUSES;
    readonly years = Array.from({ length: new Date().getFullYear() - REGISTRATION_YEAR_FROM + 1 }, (_, i) => new Date().getFullYear() - i).map((year) => ({
        value: year,
        label: `Năm ${year}`,
    }));

    keyword = new FormControl('', { nonNullable: true });
    status = new FormControl<number | null>(REGISTRATION_STATUS.PROPOSED);
    // Đăng ký năm trước vẫn có thể chờ duyệt, nên không lọc sẵn năm hiện tại kẻo sót việc
    year = new FormControl<number | null>(null);
    rows: ApprovalRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = APPROVAL_PAGE_SIZE;
    override totalRecords = 0;

    readonly columns: IColumn<ApprovalRow>[] = [
        { header: 'Mã yêu cầu', field: 'code', clickable: true, cellStyle: 'font-weight: 600; ' + NOWRAP },
        { header: 'Cơ quan nộp', field: 'agencyName' },
        { header: 'Lần nộp', field: 'submissionNoText', headerContainerStyle: 'width: 90px', cellStyle: NOWRAP },
        { header: 'Hồ sơ', field: 'dossierCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        { header: 'Đạt / không đạt', field: 'resultText', cellStyle: NOWRAP },
        { header: 'Trạng thái', field: 'status', cellViewType: CellViewTypes.BADGE, badge: (row) => findBadge(REGISTRATION_STATUSES, row.status) },
        { header: 'Ngày tiếp nhận', field: 'receivedDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy', headerContainerStyle: 'width: 130px' },
        {
            header: 'Hạn phê duyệt',
            field: 'approvalDeadline',
            cellViewType: CellViewTypes.CUSTOM_COMP,
            customComponent: ReceiveDeadlineCellComponent,
            headerContainerStyle: 'width: 130px',
        },
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    load() {
        const query: IFindPagingApproval = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        const keyword = this.keyword.value.trim();
        if (keyword) query.keyword = keyword;
        if (this.status.value) query.status = this.status.value;
        if (this.year.value) query.year = this.year.value;

        // Huỷ lượt nạp đang chạy để kết quả cũ không đè bộ lọc mới
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._approvalService
            .findPaging(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((item) => ({
                    ...item,
                    submissionNoText: item.submissionNo ? String(item.submissionNo).padStart(2, '0') : '—',
                    resultText: `${item.passedCount} / ${item.failedCount}`,
                    approvalDeadline: item.status === REGISTRATION_STATUS.PROPOSED ? item.approvalDeadline : undefined,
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

    onAction(event: ITableEvent<ApprovalRow>) {
        if (event.row) this.router.navigate([APPROVAL_URL, event.row.id]);
    }
}
