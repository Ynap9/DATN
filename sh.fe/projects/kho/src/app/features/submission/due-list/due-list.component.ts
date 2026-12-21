import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, PageHeader, SharedImports, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize, Subscription } from 'rxjs';
import { IFindPagingSubmissionDue, IViewSubmissionDue } from '@/models/submission-due.model';
import { SubmissionDueService } from '@/services/submission-due.service';
import { findBadge } from '@/shared/constants/archive.constants';
import { SUBMISSION_DUE_PAGE_SIZE, SUBMISSION_DUE_STATUS, SUBMISSION_DUE_STATUSES } from '@/shared/constants/submission.constants';
import { readErrorResponse } from '@/shared/utils/file-response';
import { DueDeadlineCellComponent } from './due-deadline-cell.component';

const SEARCH_DEBOUNCE_MS = 400;
const NOWRAP = 'white-space: nowrap';

type DueRow = IViewSubmissionDue & { registrationText: string };

// Nguồn nộp đến hạn (TT05 Đ20.2, NĐ 113 Đ17.7): mỗi cơ quan nộp đang hoạt động một dòng, quá hạn trước rồi hạn gần trước
@Component({
    selector: 'app-due-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    templateUrl: './due-list.component.html',
})
export class DueListComponent extends BaseComponent {
    private readonly _dueService = inject(SubmissionDueService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Thu nộp' }, { label: 'Nguồn nộp đến hạn' }];
    readonly statuses = SUBMISSION_DUE_STATUSES;

    keyword = new FormControl('', { nonNullable: true });
    status = new FormControl<number | null>(null);
    rows: DueRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = SUBMISSION_DUE_PAGE_SIZE;
    override totalRecords = 0;
    exporting = false;

    readonly columns: IColumn<DueRow>[] = [
        { header: 'Mã cơ quan', field: 'agencyCode', cellStyle: NOWRAP },
        { header: 'Cơ quan nộp', field: 'agencyName' },
        { header: 'Tài liệu đến năm', field: 'dueYear', headerContainerStyle: 'width: 150px' },
        { header: 'Hạn nộp', field: 'deadline', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: DueDeadlineCellComponent, headerContainerStyle: 'width: 120px' },
        {
            header: 'Tình trạng',
            field: 'status',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => ({ ...findBadge(SUBMISSION_DUE_STATUSES, row.status), label: row.statusName }),
        },
        { header: 'Đăng ký', field: 'registrationText', cellStyle: NOWRAP },
        { header: 'Đã nhắc', field: 'lastDueRemindedDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy', headerContainerStyle: 'width: 120px' },
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    load() {
        // Huỷ lượt nạp đang chạy để kết quả cũ không đè bộ lọc mới
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._dueService
            .findPaging(this.query())
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((item) => ({
                    ...item,
                    registrationText: item.status === SUBMISSION_DUE_STATUS.REGISTERED ? (item.lastRegistrationCode ?? '') : '',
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

    export() {
        this.exporting = true;
        this._dueService
            .export(this.query())
            .pipe(
                finalize(() => (this.exporting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(async (response) => {
                const error = await readErrorResponse(response);
                if (error) this.isResponseSucceed(error);
                else Utils.makeDownload(response, this._dueService.api);
            });
    }

    private query(): IFindPagingSubmissionDue {
        const query: IFindPagingSubmissionDue = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        const keyword = this.keyword.value.trim();
        if (keyword) query.keyword = keyword;
        if (this.status.value) query.status = this.status.value;
        return query;
    }
}
