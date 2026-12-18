import { Component, DestroyRef, effect, inject, input, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, SharedImports, StatusBadge } from '@app/ui';
import { finalize } from 'rxjs';
import { IArchiveDossierDocument } from '@/models/archive-dossier.model';
import { IDocumentFileFlag } from '@/models/document-file-link.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { DocumentFileLinkService } from '@/services/document-file-link.service';
import { PdfViewerComponent } from '@/shared/components/pdf-viewer/pdf-viewer.component';
import { ARCHIVE_DOCUMENT_PAGE_SIZE, archiveDocumentEditUrl, formatFileSize, shortSha } from '@/shared/constants/archive.constants';
import { DocumentFileLinkDialogComponent, IDocumentFileLinkDialogData } from '../document-file-link-dialog/document-file-link-dialog.component';

// Còn cách đáy danh sách chừng này px thì tải tiếp
const LOAD_MORE_THRESHOLD = 80;

// Tab Tài liệu: trái là danh sách văn bản (cuộn tới cuối tải tiếp), phải là PDF của văn bản đang chọn.
// Văn bản có tệp thuộc nhiều hồ sơ cùng phông mang dấu; bấm dấu dưới PDF mở hộp chọn hồ sơ gốc
@Component({
    selector: 'app-dossier-documents',
    imports: [SharedImports, StatusBadge, PdfViewerComponent],
    templateUrl: './dossier-documents.component.html',
})
export class DossierDocumentsComponent extends BaseComponent {
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _documentFileLinkService = inject(DocumentFileLinkService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly dossierId = input.required<number>();
    // Văn bản chọn sẵn (từ màn Văn bản lưu trữ); không có thì chọn văn bản đầu
    readonly documentId = input<number | null>(null);
    // Có quyền sửa và hồ sơ Đang lưu: nút ghi "Sửa đặc tả", không thì "Xem đặc tả" (màn chỉ đọc)
    readonly canEdit = input(false);

    readonly shortSha = shortSha;
    readonly formatFileSize = formatFileSize;

    documents: IArchiveDossierDocument[] = [];
    total = 0;
    pageNumber = 0;
    selected: IArchiveDossierDocument | null = null;
    pdfUrl: string | null = null;
    urlError: string | null = null;
    // Dấu tệp thuộc nhiều hồ sơ theo Id văn bản; tải một lần cho cả hồ sơ
    fileFlags = new Map<number, IDocumentFileFlag>();

    constructor() {
        super();
        effect(() => {
            this.dossierId();
            untracked(() => {
                this.documents = [];
                this.pageNumber = 0;
                this.selected = null;
                this.fileFlags = new Map();
                this.loadMore();
                this.loadFileFlags();
            });
        });
    }

    get hasMore() {
        return this.documents.length < this.total;
    }

    onScroll(event: Event) {
        const list = event.target as HTMLElement;
        if (list.scrollHeight - list.scrollTop - list.clientHeight < LOAD_MORE_THRESHOLD) this.loadMore();
    }

    // URL tạm: lấy mới mỗi lần chọn, không lưu lại
    select(document: IArchiveDossierDocument) {
        this.selected = document;
        this.pdfUrl = null;
        this.urlError = null;
        this._archiveDossierService
            .findDocumentFileUrl(document.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.selected?.id !== document.id) return;
                if (this.isResponseSucceed(res)) this.pdfUrl = res.data.url;
                else this.urlError = 'Không lấy được tệp PDF của văn bản này.';
            });
    }

    loadFileFlags() {
        const dossierId = this.dossierId();
        this._documentFileLinkService
            .findSharedFlags(dossierId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (dossierId !== this.dossierId() || !this.isResponseSucceed(res)) return;
                this.fileFlags = new Map(res.data.map((flag) => [flag.documentId, flag]));
            });
    }

    // Đóng hộp thì tải lại dấu: bản gốc có thể đã đổi, ở đây hoặc do người khác
    openFileLink() {
        if (!this.selected) return;
        const data: IDocumentFileLinkDialogData = { documentId: this.selected.id, canEdit: this.canEdit() };
        this._dialogService
            .open(DocumentFileLinkDialogComponent, { header: 'Tệp thuộc nhiều hồ sơ', width: '44rem', modal: true, closable: true, data })
            ?.onClose.subscribe(() => this.loadFileFlags());
    }

    openEdit() {
        if (this.selected) this.router.navigateByUrl(archiveDocumentEditUrl(this.selected.id));
    }

    // Trang tiếp theo; văn bản chọn sẵn chưa có trong các trang đã tải thì tải tiếp tới khi gặp
    loadMore() {
        if (this.loading || (this.pageNumber > 0 && !this.hasMore)) return;
        this.loading = true;
        this._archiveDossierService
            .findDocuments(this.dossierId(), { pageNumber: this.pageNumber + 1, pageSize: ARCHIVE_DOCUMENT_PAGE_SIZE })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.pageNumber++;
                this.documents = [...this.documents, ...res.data.items];
                this.total = res.data.totalItems;
                if (this.selected) return;
                const wanted = this.documentId();
                const found = wanted ? this.documents.find((document) => document.id === wanted) : this.documents[0];
                if (found) this.select(found);
                else if (wanted && this.hasMore) setTimeout(() => this.loadMore());
                else if (this.documents.length) this.select(this.documents[0]);
            });
    }
}
