import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { Params } from '@angular/router';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { InputNumberModule } from 'primeng/inputnumber';
import { PaginatorState } from 'primeng/paginator';
import { TabsModule } from 'primeng/tabs';
import { finalize, Subscription } from 'rxjs';
import { IFindPagingPublicDossier, IPublicDocumentType, IPublicFonds, IPublicTopic, IViewPublicDossier } from '@/models/archive-search.model';
import { IFindPagingFullText, IFullTextDocument, IFullTextOpenEvent } from '@/models/full-text-search.model';
import { ArchiveSearchService } from '@/services/archive-search.service';
import { SharedService } from '@/services/shared.service';
import { UsageCartService } from '@/services/usage-cart.service';
import { FullTextResultComponent } from '@/shared/components/full-text-result/full-text-result.component';
import { SearchKeywordInputComponent } from '@/shared/components/search-keyword-input/search-keyword-input.component';
import { DOCUMENT_ID_PARAM, FULL_TEXT_ERROR_UNAVAILABLE, PDF_PAGE_PARAM, SEARCH_TAB, SEARCH_TAB_PARAM } from '@/shared/constants/full-text-search.constants';
import { SEARCH_KEYWORD_RETENTION_MONTHS } from '@/shared/constants/search-keyword.constants';
import { numberParam } from '@/shared/utils/number-param';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { ARCHIVE_KINDS, publishLevelBadge, SEARCH_BACK_STATE, SEARCH_PAGE_SIZE, USAGE_SEARCH_URL, yearRange } from '@/shared/constants/usage.constants';
import { UsageCartPanelComponent } from '../shared/usage-cart-panel.component';
import { SearchCartCellComponent } from './search-cart-cell.component';
import { SearchCodeCellComponent } from './search-code-cell.component';

type SearchRow = IViewPublicDossier & { yearText: string };

const FILTER_KEYS = ['keyword', 'fondsId', 'fromYear', 'toYear', 'kind', 'topicId'];

// Tra cứu cho độc giả: thẻ Hồ sơ chưa tìm thì hiện chuyên đề công khai, tìm thì hiện bảng; thẻ Nội dung văn bản tìm theo chữ của tài liệu. Bộ lọc nằm trên URL để quay lại từ trang hồ sơ vẫn giữ kết quả
@Component({
    selector: 'app-search-page',
    imports: [SharedImports, PageHeader, DataTable, AppSelectComponent, InputNumberModule, TabsModule, UsageCartPanelComponent, FullTextResultComponent, SearchKeywordInputComponent],
    templateUrl: './search-page.component.html',
})
export class SearchPageComponent extends BaseComponent {
    private readonly _archiveSearchService = inject(ArchiveSearchService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;
    readonly cartService = inject(UsageCartService);
    // Độc giả lập phiếu từ kết quả tra cứu
    readonly canRequest = inject(SharedService).isGranted(PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE);
    cartVisible = false;

    readonly breadcrumbs: MenuItem[] = [{ label: 'Khai thác' }, { label: 'Tra cứu' }];
    readonly kinds = ARCHIVE_KINDS;
    readonly tabs = SEARCH_TAB;
    readonly retentionMonths = SEARCH_KEYWORD_RETENTION_MONTHS;
    readonly suggest = (keyword: string) => this._archiveSearchService.suggest(keyword);
    readonly rowsPerPageOptions = [SEARCH_PAGE_SIZE, 50, 100];

    keyword = new FormControl('', { nonNullable: true });
    fondsId = new FormControl<number | null>(null);
    fromYear = new FormControl<number | null>(null);
    toYear = new FormControl<number | null>(null);
    kind = new FormControl<number | null>(null);
    documentTypeId = new FormControl<number | null>(null);
    topicId: number | null = null;
    activeTab: string = SEARCH_TAB.DOSSIER;

    fonds: IPublicFonds[] = [];
    topics: IPublicTopic[] = [];
    documentTypes: IPublicDocumentType[] = [];
    dossiers: SearchRow[] = [];
    fullTextItems: IFullTextDocument[] = [];
    searchedKeyword = '';
    unavailable = false;
    searched = false;
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = SEARCH_PAGE_SIZE;
    override totalRecords = 0;

    readonly columns: IColumn<SearchRow>[] = [
        { header: 'Mã', field: 'fileCode', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: SearchCodeCellComponent, headerContainerStyle: 'width: 170px' },
        { header: 'Tiêu đề', field: 'title' },
        { header: 'Phông', field: 'fondsName' },
        { header: 'Thời gian', field: 'yearText', headerContainerStyle: 'width: 120px' },
        { header: 'Loại', field: 'kindName', headerContainerStyle: 'width: 120px' },
        { header: 'Công bố', field: 'publishLevel', cellViewType: CellViewTypes.BADGE, badge: (row) => publishLevelBadge(row.publishLevel), headerContainerStyle: 'width: 110px' },
        ...(this.canRequest
            ? [{ header: '', key: 'cart', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: SearchCartCellComponent, headerContainerStyle: 'width: 150px' }]
            : []),
    ];

    override ngOnInit(): void {
        this._archiveSearchService
            .findFonds()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.fonds = res.data;
            });
        this._archiveSearchService
            .findTopics()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.topics = res.data;
            });
        this._archiveSearchService
            .findDocumentTypes()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.documentTypes = res.data;
            });
        this._activatedRoute.queryParams.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => this.applyParams(params));
    }

    search() {
        this.navigate({ ...this.formParams(), topicId: this.topicId });
    }

    // Đổi thẻ giữ từ khoá và bộ lọc, về trang đầu
    onTabChange(value: string | number | undefined) {
        this.navigate({ ...this.formParams(), topicId: this.topicId, [SEARCH_TAB_PARAM]: value === SEARCH_TAB.CONTENT ? value : null });
    }

    toggleTopic(topic: IPublicTopic) {
        this.navigate({ ...this.formParams(), topicId: topic.id === this.topicId ? null : topic.id });
    }

    reset() {
        this.navigate({ [SEARCH_TAB_PARAM]: this.formParams()[SEARCH_TAB_PARAM] });
    }

    topicYears(topic: IPublicTopic) {
        return yearRange(topic.fromYear, topic.toYear);
    }

    onPageChange(event: PaginatorState) {
        const params = this._activatedRoute.snapshot.queryParams;
        this.navigate({ ...params, page: (event.page ?? 0) + 1, size: event.rows ?? this.pageSize });
    }

    onAction(event: ITableEvent<SearchRow>) {
        if (event.type !== TableEventTypes.CELL_CLICK || !event.row) return;
        this.router.navigateByUrl(`${USAGE_SEARCH_URL}/${event.row.id}`, { state: { [SEARCH_BACK_STATE]: true } });
    }

    openDocument(event: IFullTextOpenEvent) {
        this.router.navigate([USAGE_SEARCH_URL, event.item.dossierId], {
            queryParams: { [DOCUMENT_ID_PARAM]: event.item.documentId, [PDF_PAGE_PARAM]: event.pageNumber },
            state: { [SEARCH_BACK_STATE]: true },
        });
    }

    private navigate(params: Params) {
        const queryParams = Object.fromEntries(Object.entries(params).filter(([, value]) => value !== null && value !== undefined && value !== ''));
        this.router.navigate([USAGE_SEARCH_URL], { queryParams });
    }

    private formParams(): Params {
        const fromYear = this.fromYear.value;
        const toYear = this.toYear.value;
        // Gõ ngược khoảng năm thì đảo lại thay vì trả rỗng
        const swap = fromYear !== null && toYear !== null && fromYear > toYear;
        return {
            keyword: this.keyword.value.trim(),
            fondsId: this.fondsId.value,
            fromYear: swap ? toYear : fromYear,
            toYear: swap ? fromYear : toYear,
            kind: this.kind.value,
            documentTypeId: this.documentTypeId.value,
            [SEARCH_TAB_PARAM]: this.activeTab === SEARCH_TAB.CONTENT ? this.activeTab : null,
            size: this.pageSize === SEARCH_PAGE_SIZE ? null : this.pageSize,
        };
    }

    private applyParams(params: Params) {
        this.keyword.setValue(typeof params['keyword'] === 'string' ? params['keyword'] : '');
        this.fondsId.setValue(numberParam(params, 'fondsId'));
        this.fromYear.setValue(numberParam(params, 'fromYear'));
        this.toYear.setValue(numberParam(params, 'toYear'));
        this.kind.setValue(numberParam(params, 'kind'));
        this.documentTypeId.setValue(numberParam(params, 'documentTypeId'));
        this.topicId = numberParam(params, 'topicId');
        this.activeTab = params[SEARCH_TAB_PARAM] === SEARCH_TAB.CONTENT ? SEARCH_TAB.CONTENT : SEARCH_TAB.DOSSIER;
        this.pageNumber = numberParam(params, 'page') ?? this.START_PAGE_NUMBER;
        this.pageSize = numberParam(params, 'size') ?? SEARCH_PAGE_SIZE;
        this.searchedKeyword = this.keyword.value.trim();
        this.unavailable = false;
        // Tìm nội dung phải có từ khoá; tìm hồ sơ chỉ cần một điều kiện
        this.searched = this.activeTab === SEARCH_TAB.CONTENT ? !!this.searchedKeyword : FILTER_KEYS.some((key) => params[key] !== undefined && params[key] !== '');
        // Huỷ lượt nạp đang chạy: lượt cũ trả về sau không được đè kết quả lọc mới
        this._loadSubscription?.unsubscribe();
        this.fullTextItems = [];
        if (!this.searched) {
            this.loading = false;
            this.dossiers = [];
            this.totalRecords = 0;
        } else if (this.activeTab === SEARCH_TAB.CONTENT) {
            this.loadFullText();
        } else {
            this.load();
        }
    }

    private loadFullText() {
        this.loading = true;
        const query: IFindPagingFullText = { pageNumber: this.pageNumber, pageSize: this.pageSize, keyword: this.searchedKeyword };
        if (this.fondsId.value) query.fondsId = this.fondsId.value;
        if (this.fromYear.value) query.fromYear = this.fromYear.value;
        if (this.toYear.value) query.toYear = this.toYear.value;
        if (this.documentTypeId.value) query.documentTypeId = this.documentTypeId.value;
        this._loadSubscription = this._archiveSearchService
            .searchFullText(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                this.unavailable = res.code === FULL_TEXT_ERROR_UNAVAILABLE;
                if (!this.isResponseSucceed(res, !this.unavailable)) return;
                this.fullTextItems = res.data.items;
                this.totalRecords = res.data.totalItems;
            });
    }

    private load() {
        this.loading = true;
        const query: IFindPagingPublicDossier = { pageNumber: this.pageNumber, pageSize: this.pageSize };
        const keyword = this.keyword.value.trim();
        if (keyword) query.keyword = keyword;
        if (this.fondsId.value) query.fondsId = this.fondsId.value;
        if (this.fromYear.value) query.fromYear = this.fromYear.value;
        if (this.toYear.value) query.toYear = this.toYear.value;
        if (this.kind.value) query.kind = this.kind.value;
        if (this.topicId) query.topicId = this.topicId;
        this._loadSubscription = this._archiveSearchService
            .search(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.dossiers = res.data.items.map((item) => ({ ...item, yearText: yearRange(item.fromYear, item.toYear) }));
                    this.totalRecords = res.data.totalItems;
                }
            });
    }
}
