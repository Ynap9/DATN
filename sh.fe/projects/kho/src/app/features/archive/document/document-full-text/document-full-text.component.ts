import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { Params } from '@angular/router';
import { AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { InputNumberModule } from 'primeng/inputnumber';
import { PaginatorState } from 'primeng/paginator';
import { finalize, Subscription } from 'rxjs';
import { IArchiveDocumentType } from '@/models/archive-document.model';
import { IArchiveTreeFonds } from '@/models/archive-dossier.model';
import { IFindPagingFullText, IFullTextDocument, IFullTextOpenEvent } from '@/models/full-text-search.model';
import { ArchiveDocumentService } from '@/services/archive-document.service';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { FullTextResultComponent } from '@/shared/components/full-text-result/full-text-result.component';
import { SearchKeywordInputComponent } from '@/shared/components/search-keyword-input/search-keyword-input.component';
import { ARCHIVE_DOCUMENT_URL, archiveGroupLabel } from '@/shared/constants/archive.constants';
import { FULL_TEXT_ERROR_UNAVAILABLE, FULL_TEXT_PAGE_SIZE, PDF_PAGE_PARAM, SEARCH_TAB, SEARCH_TAB_PARAM } from '@/shared/constants/full-text-search.constants';
import { SEARCH_KEYWORD_RETENTION_MONTHS } from '@/shared/constants/search-keyword.constants';
import { SEARCH_BACK_STATE } from '@/shared/constants/usage.constants';
import { numberParam } from '@/shared/utils/number-param';

// Thẻ Nội dung văn bản của màn Tìm văn bản. Bộ lọc nằm trên URL để quay lại từ màn xem văn bản vẫn giữ kết quả
@Component({
    selector: 'app-document-full-text',
    imports: [SharedImports, AppSelectComponent, InputNumberModule, FullTextResultComponent, SearchKeywordInputComponent],
    templateUrl: './document-full-text.component.html',
})
export class DocumentFullTextComponent extends BaseComponent {
    private readonly _archiveDocumentService = inject(ArchiveDocumentService);
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _destroyRef = inject(DestroyRef);
    private _loadSubscription?: Subscription;
    readonly retentionMonths = SEARCH_KEYWORD_RETENTION_MONTHS;
    readonly suggest = (keyword: string) => this._archiveDocumentService.suggest(keyword);

    keyword = new FormControl('', { nonNullable: true });
    fondsId = new FormControl<number | null>(null);
    groupId = new FormControl<number | null>(null);
    documentTypeId = new FormControl<number | null>(null);
    fromYear = new FormControl<number | null>(null);
    toYear = new FormControl<number | null>(null);

    fondsList: IArchiveTreeFonds[] = [];
    fondsOptions: { value: number; label: string }[] = [];
    groupOptions: { value: number; label: string }[] = [];
    documentTypeOptions: (IArchiveDocumentType & { label: string })[] = [];

    items: IFullTextDocument[] = [];
    searchedKeyword = '';
    unavailable = false;
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = FULL_TEXT_PAGE_SIZE;
    override totalRecords = 0;

    override ngOnInit(): void {
        this._archiveDossierService
            .findTree()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.fondsList = res.data.fonds;
                this.fondsOptions = res.data.fonds.map((fonds) => ({ value: fonds.id, label: `${fonds.code} · ${fonds.name}` }));
                this.setGroupOptions();
            });
        this._archiveDocumentService
            .findDocumentTypes()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.documentTypeOptions = res.data.map((type) => ({ ...type, label: `${type.code} · ${type.name}` }));
            });
        this._activatedRoute.queryParams.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => {
            if (params[SEARCH_TAB_PARAM] === SEARCH_TAB.CONTENT) this.applyParams(params);
        });
    }

    onFondsChange() {
        this.groupId.setValue(null);
        this.search();
    }

    search() {
        const fromYear = this.fromYear.value;
        const toYear = this.toYear.value;
        // Gõ ngược khoảng năm thì đảo lại thay vì trả rỗng
        const swap = fromYear !== null && toYear !== null && fromYear > toYear;
        this.navigate({
            keyword: this.keyword.value.trim(),
            fondsId: this.fondsId.value,
            groupId: this.groupId.value,
            documentTypeId: this.documentTypeId.value,
            fromYear: swap ? toYear : fromYear,
            toYear: swap ? fromYear : toYear,
            size: this.pageSize === FULL_TEXT_PAGE_SIZE ? null : this.pageSize,
        });
    }

    onPageChange(event: PaginatorState) {
        this.navigate({ ...this._activatedRoute.snapshot.queryParams, page: (event.page ?? 0) + 1, size: event.rows ?? this.pageSize });
    }

    open(event: IFullTextOpenEvent) {
        this.router.navigate([ARCHIVE_DOCUMENT_URL, event.item.documentId], {
            queryParams: { [PDF_PAGE_PARAM]: event.pageNumber },
            state: { [SEARCH_BACK_STATE]: true },
        });
    }

    private navigate(params: Params) {
        const queryParams = Object.fromEntries(Object.entries(params).filter(([, value]) => value !== null && value !== undefined && value !== ''));
        this.router.navigate([ARCHIVE_DOCUMENT_URL], { queryParams: { ...queryParams, [SEARCH_TAB_PARAM]: SEARCH_TAB.CONTENT } });
    }

    // Nhóm theo phông đã chọn, thụt lề theo cấp; cây phông có thể về sau URL nên gọi ở cả hai nơi
    private setGroupOptions() {
        const fonds = this.fondsList.find((item) => item.id === this.fondsId.value);
        this.groupOptions = (fonds?.groups ?? []).map((group) => ({
            value: group.id,
            label: `${'\u00a0'.repeat((group.level - 1) * 3)}${archiveGroupLabel(group)}`,
        }));
    }

    private applyParams(params: Params) {
        this.keyword.setValue(typeof params['keyword'] === 'string' ? params['keyword'] : '');
        this.fondsId.setValue(numberParam(params, 'fondsId'));
        this.groupId.setValue(numberParam(params, 'groupId'));
        this.documentTypeId.setValue(numberParam(params, 'documentTypeId'));
        this.fromYear.setValue(numberParam(params, 'fromYear'));
        this.toYear.setValue(numberParam(params, 'toYear'));
        this.pageNumber = numberParam(params, 'page') ?? this.START_PAGE_NUMBER;
        this.pageSize = numberParam(params, 'size') ?? FULL_TEXT_PAGE_SIZE;
        this.setGroupOptions();
        // Huỷ lượt tìm đang chạy: lượt cũ trả về sau không được đè kết quả mới
        this._loadSubscription?.unsubscribe();
        this.searchedKeyword = this.keyword.value.trim();
        this.unavailable = false;
        this.items = [];
        this.totalRecords = 0;
        if (!this.searchedKeyword) return;
        const query: IFindPagingFullText = { pageNumber: this.pageNumber, pageSize: this.pageSize, keyword: this.searchedKeyword };
        if (this.fondsId.value) query.fondsId = this.fondsId.value;
        if (this.groupId.value) query.groupId = this.groupId.value;
        if (this.documentTypeId.value) query.documentTypeId = this.documentTypeId.value;
        if (this.fromYear.value) query.fromYear = this.fromYear.value;
        if (this.toYear.value) query.toYear = this.toYear.value;
        this.loading = true;
        this._loadSubscription = this._archiveDocumentService
            .searchFullText(query)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                this.unavailable = res.code === FULL_TEXT_ERROR_UNAVAILABLE;
                if (!this.isResponseSucceed(res, !this.unavailable)) return;
                this.items = res.data.items;
                this.totalRecords = res.data.totalItems;
            });
    }
}
