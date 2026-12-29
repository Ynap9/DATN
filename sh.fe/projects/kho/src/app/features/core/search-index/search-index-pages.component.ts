import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, SharedImports, TableEventTypes } from '@app/ui';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, Subscription } from 'rxjs';
import { ISearchIndexPage } from '@/models/search-index.model';
import { SearchIndexService } from '@/services/search-index.service';
import { ARCHIVE_DOSSIER_URL } from '@/shared/constants/archive.constants';
import { SEARCH_INDEX_ERROR_PAGE_SIZE, SEARCH_INDEX_SOURCES } from '@/shared/constants/search-index.constants';
import { SearchIndexPageDialogComponent } from './search-index-page-dialog.component';

const PREVIEW_LENGTH = 160;

type PageRow = ISearchIndexPage & { preview: string };

// Chữ từng trang đang lưu trong cơ sở dữ liệu, nguồn để lập chỉ mục
@Component({
    selector: 'app-search-index-pages',
    imports: [SharedImports, DataTable, AppSelectComponent],
    templateUrl: './search-index-pages.component.html',
})
export class SearchIndexPagesComponent extends BaseComponent {
    private readonly _searchIndexService = inject(SearchIndexService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;

    readonly sources = SEARCH_INDEX_SOURCES;
    readonly columns: IColumn<PageRow>[] = [
        { header: 'Hồ sơ', field: 'fileCode', clickable: true, cellStyle: 'white-space: nowrap' },
        { header: 'Văn bản', field: 'docId', cellStyle: 'white-space: nowrap' },
        { header: 'Trang', field: 'pageNumber', headerContainerStyle: 'width: 80px' },
        { header: 'Nội dung', field: 'preview', clickable: true, cellStyle: 'min-width: 320px' },
        {
            header: 'Nguồn chữ',
            field: 'source',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => this.sources.find((item) => item.value === row.source) ?? { label: '—', tone: 'gray' },
            headerContainerStyle: 'width: 140px',
        },
        { header: 'Ngày tách chữ', field: 'createdDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy HH:mm', headerContainerStyle: 'width: 150px' },
    ];

    keyword = new FormControl('', { nonNullable: true });
    source = new FormControl<number | null>(null);
    pages: PageRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = SEARCH_INDEX_ERROR_PAGE_SIZE;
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

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onAction(event: ITableEvent<PageRow>) {
        if (!event.row || event.type !== TableEventTypes.CELL_CLICK) return;
        if (event.field === 'fileCode') this.router.navigateByUrl(`${ARCHIVE_DOSSIER_URL}/${event.row.dossierId}`);
        else {
            this._dialogService.open(SearchIndexPageDialogComponent, {
                header: `${event.row.docId} · trang ${event.row.pageNumber}`,
                width: '56rem',
                modal: true,
                closable: true,
                data: event.row,
            });
        }
    }

    toNumber(value: number): string {
        return value.toLocaleString('vi-VN');
    }

    private load() {
        // Lượt lọc cũ trả về sau không được đè lượt mới
        this._loadSubscription?.unsubscribe();
        const source = this.source.value;
        this.loading = true;
        this._loadSubscription = this._searchIndexService
            .findPagePaging({ pageNumber: this.pageNumber, pageSize: this.pageSize, keyword: this.keyword.value, ...(source === null ? {} : { source }) })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.loading = false;
                    if (!this.isResponseSucceed(res)) return;
                    this.pages = res.data.items.map((item) => ({ ...item, preview: this.toPreview(item.text) }));
                    this.totalRecords = res.data.totalItems;
                },
                error: () => (this.loading = false),
            });
    }

    private toPreview(text: string): string {
        const line = text.replace(/\s+/g, ' ').trim();
        return line.length > PREVIEW_LENGTH ? `${line.slice(0, PREVIEW_LENGTH)}…` : line || '—';
    }
}
