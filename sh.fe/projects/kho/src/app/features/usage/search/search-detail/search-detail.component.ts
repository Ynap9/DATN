import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, IBaseResponse, PageHeader, SharedImports, StatusBadge } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { finalize, Subscription } from 'rxjs';
import { IPublicDocument, IPublicDossierDetail } from '@/models/archive-search.model';
import { ArchiveSearchService } from '@/services/archive-search.service';
import { SharedService } from '@/services/shared.service';
import { UsageCartService } from '@/services/usage-cart.service';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { PdfViewerComponent } from '@/shared/components/pdf-viewer/pdf-viewer.component';
import { UsageCartPanelComponent } from '../../shared/usage-cart-panel.component';
import { DOCUMENT_ID_PARAM, PDF_PAGE_PARAM } from '@/shared/constants/full-text-search.constants';
import { numberParam } from '@/shared/utils/number-param';
import { PUBLISH_LEVEL, PUBLISH_LEVELS, SEARCH_BACK_STATE, USAGE_SEARCH_URL } from '@/shared/constants/usage.constants';

// Hồ sơ công bố cho độc giả: mục lục văn bản; mức toàn văn thì xem bản đọc ngay trong trang (không tải, không in)
@Component({
    selector: 'app-search-detail',
    imports: [SharedImports, PageHeader, StatusBadge, PdfViewerComponent, UsageCartPanelComponent],
    templateUrl: './search-detail.component.html',
})
export class SearchDetailComponent extends BaseComponent {
    private readonly _archiveSearchService = inject(ArchiveSearchService);
    private readonly _destroyRef = inject(DestroyRef);
    readonly cartService = inject(UsageCartService);
    readonly canRequest = inject(SharedService).isGranted(PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE);
    private _readingSubscription?: Subscription;
    // Bấm văn bản khác lúc bản đọc cũ chưa về thì bỏ kết quả cũ
    private _readingToken = 0;

    breadcrumbs: MenuItem[] = [];
    dossier: IPublicDossierDetail | null = null;
    documents: IPublicDocument[] = [];
    selected: IPublicDocument | null = null;
    pdf: ArrayBuffer | null = null;
    startPage: number | null = null;
    readingError: string | null = null;
    reading = false;
    notFound = false;
    cartVisible = false;

    get isFullText() {
        return this.dossier?.publishLevel === PUBLISH_LEVEL.FULL_TEXT;
    }

    get levelBadge() {
        const level = PUBLISH_LEVELS.find((item) => item.value === this.dossier?.publishLevel);
        return { label: this.dossier?.publishLevelName ?? '', tone: level?.tone ?? 'gray' };
    }

    override ngOnInit(): void {
        this._activatedRoute.paramMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => this.load(Number(params.get('dossierId'))));
    }

    // Vào từ trang tra cứu thì lùi lịch sử để giữ đúng kết quả tìm; mở thẳng link thì về trang tra cứu
    back() {
        if (window.history.state?.[SEARCH_BACK_STATE]) window.history.back();
        else this.openSearch();
    }

    openSearch() {
        this.router.navigateByUrl(USAGE_SEARCH_URL);
    }

    // Phiếu đọc theo hồ sơ
    addDossierToCart() {
        const dossier = this.dossier!;
        this.cartService.addDossier({ dossierId: dossier.id, fileCode: dossier.fileCode, title: dossier.title });
    }

    // Phiếu sao theo văn bản
    addDocumentToCart(document: IPublicDocument) {
        const dossier = this.dossier!;
        const pages = Number(document.numberOfPage);
        this.cartService.addDocument({
            dossierId: dossier.id,
            fileCode: dossier.fileCode,
            title: dossier.title,
            documentId: document.id,
            docId: document.docId,
            subject: document.subject,
            numberOfPage: Number.isInteger(pages) && pages > 0 ? pages : null,
        });
    }

    documentNumber(document: IPublicDocument) {
        return [document.codeNumber, document.codeNotation].filter(Boolean).join('/');
    }

    select(document: IPublicDocument, startPage: number | null = null) {
        if (!this.isFullText || document.id === this.selected?.id) return;
        this.selected = document;
        this.startPage = startPage;
        this.pdf = null;
        this.readingError = null;
        this.reading = true;
        const token = ++this._readingToken;
        this._readingSubscription?.unsubscribe();
        this._readingSubscription = this._archiveSearchService
            .readingCopy(document.id)
            .pipe(
                finalize(() => {
                    if (token === this._readingToken) this.reading = false;
                }),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: async (response) => {
                    const blob = response.body;
                    if (!blob || token !== this._readingToken) return;
                    // Lỗi nghiệp vụ đến dưới dạng JSON ApiResponse trong blob
                    if (!blob.type.includes('pdf')) {
                        this.readingError = await this.errorMessage(blob);
                        return;
                    }
                    const pdf = await blob.arrayBuffer();
                    if (token === this._readingToken) this.pdf = pdf;
                },
                error: () => {
                    if (token === this._readingToken) this.readingError = 'Không tải được bản đọc';
                },
            });
    }

    private load(id: number) {
        this.dossier = null;
        this.documents = [];
        this.selected = null;
        this.pdf = null;
        this.notFound = false;
        this.loading = true;
        this._archiveSearchService
            .findDossier(id)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this.notFound = true;
                    return;
                }
                this.dossier = res.data;
                this.breadcrumbs = [{ label: 'Khai thác' }, { label: 'Tra cứu', routerLink: USAGE_SEARCH_URL }, { label: res.data.fileCode }];
                this.loadDocuments(id);
            });
    }

    private loadDocuments(id: number) {
        this._archiveSearchService
            .findDocuments(id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.documents = res.data;
                if (!this.documents.length) return;
                // Mở từ kết quả tìm nội dung: đúng văn bản, đúng trang
                const params = this._activatedRoute.snapshot.queryParams;
                const target = this.documents.find((document) => document.id === numberParam(params, DOCUMENT_ID_PARAM));
                this.select(target ?? this.documents[0], target ? numberParam(params, PDF_PAGE_PARAM) : null);
            });
    }

    private async errorMessage(blob: Blob) {
        try {
            const response = JSON.parse(await blob.text()) as IBaseResponse;
            return response.message || 'Không tải được bản đọc';
        } catch {
            return 'Không tải được bản đọc';
        }
    }
}
