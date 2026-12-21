import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize, Subscription } from 'rxjs';
import { IFindPagingReader, IReader } from '@/models/reader.model';
import { ReaderService } from '@/services/reader.service';
import { findBadge } from '@/shared/constants/archive.constants';
import { READER_STATUS, READER_STATUSES, USAGE_PAGE_SIZE, USAGE_READER_URL } from '@/shared/constants/usage.constants';
import { UsageDeadlineCellComponent } from '../shared/usage-deadline-cell.component';

const SEARCH_DEBOUNCE_MS = 400;
const NOWRAP = 'white-space: nowrap';

// Đăng ký độc giả: hạn duyệt chỉ hiện khi còn Chờ duyệt
@Component({
    selector: 'app-reader-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    templateUrl: './reader-list.component.html',
})
export class ReaderListComponent extends BaseComponent {
    private readonly _readerService = inject(ReaderService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Khai thác' }, { label: 'Độc giả' }];
    readonly statuses = READER_STATUSES;

    keyword = new FormControl('', { nonNullable: true });
    status = new FormControl<number | null>(null);
    rows: IReader[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = USAGE_PAGE_SIZE;
    override totalRecords = 0;

    readonly columns: IColumn<IReader>[] = [
        { header: 'Họ và tên', field: 'fullName', clickable: true, cellStyle: 'font-weight: 600' },
        { header: 'Số định danh / hộ chiếu', field: 'identityNo', cellStyle: NOWRAP },
        { header: 'Quốc tịch', field: 'nationalityName', cellStyle: NOWRAP },
        { header: 'Cơ quan công tác', field: 'organization' },
        { header: 'Đối tượng', field: 'organizationScopeName', cellStyle: NOWRAP },
        { header: 'Trạng thái', field: 'status', cellViewType: CellViewTypes.BADGE, badge: (row) => findBadge(READER_STATUSES, row.status) },
        { header: 'Hạn duyệt', field: 'deadline', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: UsageDeadlineCellComponent, headerContainerStyle: 'width: 120px' },
        { header: 'Ngày gửi', field: 'createdDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy HH:mm', headerContainerStyle: 'width: 140px' },
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    load() {
        const query: IFindPagingReader = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        const keyword = this.keyword.value.trim();
        if (keyword) query.keyword = keyword;
        if (this.status.value) query.status = this.status.value;

        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._readerService
            .findPaging(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items.map((item) => ({ ...item, deadline: item.status === READER_STATUS.PENDING ? item.deadline : '' }));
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

    onAction(event: ITableEvent<IReader>) {
        if (event.type === TableEventTypes.CELL_CLICK) this.router.navigate([USAGE_READER_URL, event.row!.id]);
    }
}
