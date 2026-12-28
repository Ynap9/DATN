import { formatDate } from '@angular/common';
import { Component, DestroyRef, inject, LOCALE_ID } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppCalendarComponent, AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, PageHeader, SharedImports, Utils } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize, merge, skip, startWith, Subscription } from 'rxjs';
import { IFindPagingSearchKeyword, ISearchKeywordUser, IViewSearchKeyword } from '@/models/search-keyword.model';
import { SearchKeywordService } from '@/services/search-keyword.service';
import { SEARCH_AUDIENCES, SEARCH_KEYWORD_DEFAULT_RANGE_DAYS, SEARCH_KEYWORD_PAGE_SIZE } from '@/shared/constants/search-keyword.constants';
import { readErrorResponse } from '@/shared/utils/file-response';

const DAY_MS = 24 * 60 * 60 * 1000;
const DATE_VALUE_FORMAT = 'yyyy-MM-dd';

function onRealChange<T>(control: FormControl<T>) {
    return control.valueChanges.pipe(startWith(control.value), distinctUntilChanged(), skip(1));
}

// Từ khoá người dùng đã tìm, để đối soát (chỉ đọc), mặc định 30 ngày gần nhất; Xuất Excel dùng đúng bộ lọc đang chọn
@Component({
    selector: 'app-search-keyword-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent, AppCalendarComponent, IconFieldModule, InputIconModule],
    templateUrl: './search-keyword-list.component.html',
})
export class SearchKeywordListComponent extends BaseComponent {
    private readonly _searchKeywordService = inject(SearchKeywordService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _locale = inject(LOCALE_ID);
    private _loadSubscription?: Subscription;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Khai thác' }, { label: 'Từ khoá đã tìm' }];
    readonly audiences = SEARCH_AUDIENCES;

    fromDate = new FormControl<string | null>(formatDate(Date.now() - SEARCH_KEYWORD_DEFAULT_RANGE_DAYS * DAY_MS, DATE_VALUE_FORMAT, this._locale));
    toDate = new FormControl<string | null>(formatDate(Date.now(), DATE_VALUE_FORMAT, this._locale));
    userId = new FormControl<string | null>(null);
    audience = new FormControl<number | null>(null);
    keyword = new FormControl('', { nonNullable: true });
    users: ISearchKeywordUser[] = [];
    items: IViewSearchKeyword[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = SEARCH_KEYWORD_PAGE_SIZE;
    override totalRecords = 0;
    exporting = false;

    readonly columns: IColumn<IViewSearchKeyword>[] = [
        { header: 'Thời điểm', field: 'createdDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy HH:mm:ss', headerContainerStyle: 'width: 180px' },
        { header: 'Người', field: 'userName', headerContainerStyle: 'width: 220px' },
        { header: 'Nhóm', field: 'audienceName', headerContainerStyle: 'width: 110px' },
        { header: 'Từ khoá', field: 'keyword' },
        { header: 'Nơi tìm', field: 'searchTabName', headerContainerStyle: 'width: 170px' },
        { header: 'Kết quả', field: 'resultCount', headerContainerStyle: 'width: 100px' },
    ];

    override ngOnInit(): void {
        // Ô ngày / ô chọn tự phát lại giá trị đang có lúc mở màn: chỉ nạp lại khi giá trị thật sự đổi
        merge(onRealChange(this.fromDate), onRealChange(this.toDate), onRealChange(this.userId), onRealChange(this.audience))
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.keyword.valueChanges
            .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this._searchKeywordService
            .findUsers()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.users = res.data;
            });
        this.load();
    }

    load() {
        // Huỷ lượt nạp đang chạy: lượt cũ trả về sau không được đè kết quả lọc mới
        this._loadSubscription?.unsubscribe();
        this.loading = true;
        this._loadSubscription = this._searchKeywordService
            .findPaging({ pageNumber: this.pageNumber, pageSize: this.pageSize, ...this.filter() })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.items = [...res.data.items];
                    this.totalRecords = res.data.totalItems;
                }
            });
    }

    export() {
        this.exporting = true;
        this._searchKeywordService
            .export(this.filter())
            .pipe(
                finalize(() => (this.exporting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(async (response) => {
                const error = await readErrorResponse(response);
                if (error) {
                    this.isResponseSucceed(error);
                    return;
                }
                Utils.makeDownload(response, this._searchKeywordService.api);
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    search() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.load();
    }

    private filter(): Omit<IFindPagingSearchKeyword, 'pageNumber' | 'pageSize'> {
        const keyword = this.keyword.value.trim();
        return {
            ...(this.fromDate.value ? { fromDate: this.fromDate.value } : {}),
            ...(this.toDate.value ? { toDate: this.toDate.value } : {}),
            ...(this.userId.value ? { userId: this.userId.value } : {}),
            ...(this.audience.value !== null ? { audience: this.audience.value } : {}),
            ...(keyword ? { keyword } : {}),
        };
    }
}
