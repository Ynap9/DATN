import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, StatusBadge } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { finalize } from 'rxjs';
import { IArchiveDossierDetail, IArchiveDossierDocument } from '@/models/archive-dossier.model';
import { IDocumentFileFlag } from '@/models/document-file-link.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import { DocumentFileLinkService } from '@/services/document-file-link.service';
import { SharedService } from '@/services/shared.service';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import {
    ARCHIVE_DATA_LABEL,
    ARCHIVE_DOSSIER_STATUS,
    ARCHIVE_DOSSIER_STATUSES,
    ARCHIVE_DOSSIER_URL,
    archiveDocumentEditUrl,
    findBadge,
    FONDS_URL,
    fondsDossierUrl,
} from '@/shared/constants/archive.constants';
import { DocumentFileLinkDialogComponent, IDocumentFileLinkDialogData } from '../document-file-link-dialog/document-file-link-dialog.component';

const RIGHT = 'text-align: right';

const DOCUMENT_ACTIONS = {
    OPEN: 'open',
    FILE_LINK: 'file-link',
} as const;

// Dữ liệu lưu trữ cấp văn bản: bảng văn bản của một hồ sơ; đặc tả, lịch sử của hồ sơ xem ở Thông tin hồ sơ.
// Văn bản có tệp thuộc nhiều hồ sơ cùng phông có thêm mục mở hộp chọn hồ sơ gốc
@Component({
    selector: 'app-dossier-document-page',
    imports: [SharedImports, PageHeader, StatusBadge, DataTable],
    templateUrl: './dossier-document-page.component.html',
})
export class DossierDocumentPageComponent extends BaseComponent {
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _documentFileLinkService = inject(DocumentFileLinkService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_ARCHIVE_UPDATE);
    readonly dossierId = Number(this._activatedRoute.snapshot.paramMap.get('id'));

    dossier: IArchiveDossierDetail | null = null;
    breadcrumbs: MenuItem[] = [];
    documents: IArchiveDossierDocument[] = [];
    documentLoading = false;
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 25;
    override totalRecords = 0;
    // Dấu tệp thuộc nhiều hồ sơ theo Id văn bản; tải một lần cho cả hồ sơ
    fileFlags = new Map<number, IDocumentFileFlag>();

    columns: IColumn<IArchiveDossierDocument>[] = [
        { header: 'STT', field: 'orderNo', headerContainerStyle: 'width: 70px', cellStyle: 'white-space: nowrap' },
        { header: 'Mã văn bản', field: 'docId', clickable: true, cellStyle: 'font-weight: 600; white-space: nowrap' },
        { header: 'Trích yếu', field: 'subject', cellStyle: 'min-width: 320px' },
        { header: 'Ngày', field: 'issuedDate', cellStyle: 'white-space: nowrap' },
        { header: 'Trang', field: 'numberOfPage', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        {
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 90px; text-align: center',
            actions: [
                { type: DOCUMENT_ACTIONS.OPEN, label: 'Xem và sửa văn bản', icon: 'pi pi-eye', visible: () => !this.isDestroyed },
                {
                    type: DOCUMENT_ACTIONS.FILE_LINK,
                    label: 'Tệp có ở nhiều hồ sơ',
                    icon: 'pi pi-clone',
                    visible: (row: IArchiveDossierDocument) => this.fileFlags.has(row.id),
                },
            ],
        },
    ];

    override ngOnInit(): void {
        this.loadDossier();
        this.load();
        this.loadFileFlags();
    }

    // Hồ sơ Đã hủy chỉ còn đặc tả, tệp đã xoá nên không mở văn bản
    get isDestroyed() {
        return this.dossier?.status === ARCHIVE_DOSSIER_STATUS.DESTROYED;
    }

    get statusBadge() {
        return this.dossier && this.dossier.status !== ARCHIVE_DOSSIER_STATUS.ACTIVE ? findBadge(ARCHIVE_DOSSIER_STATUSES, this.dossier.status) : null;
    }

    load() {
        this.documentLoading = true;
        this._archiveDossierService
            .findDocuments(this.dossierId, { pageNumber: this.pageNumber, pageSize: this.pageSize })
            .pipe(
                finalize(() => (this.documentLoading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.documents = res.data.items;
                this.totalRecords = res.data.totalItems;
            });
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.pageSize = event.rows ?? this.pageSize;
        this.load();
    }

    onAction(event: ITableEvent<IArchiveDossierDocument>) {
        if (!event.row) return;
        if (event.type === DOCUMENT_ACTIONS.FILE_LINK) this.openFileLink(event.row.id);
        else if (!this.isDestroyed) this.router.navigateByUrl(archiveDocumentEditUrl(event.row.id));
    }

    // Chọn hồ sơ gốc chỉ khi có quyền sửa và hồ sơ Đang lưu; đóng hộp thì tải lại dấu vì bản gốc có thể đã đổi
    private openFileLink(documentId: number) {
        const data: IDocumentFileLinkDialogData = { documentId, canEdit: this.canUpdate && this.dossier?.status === ARCHIVE_DOSSIER_STATUS.ACTIVE };
        this._dialogService
            .open(DocumentFileLinkDialogComponent, { header: 'Tệp thuộc nhiều hồ sơ', width: '44rem', modal: true, closable: true, data })
            ?.onClose.subscribe(() => this.loadFileFlags());
    }

    private loadFileFlags() {
        this._documentFileLinkService
            .findSharedFlags(this.dossierId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) this.fileFlags = new Map(res.data.map((flag) => [flag.documentId, flag]));
            });
    }

    openDossierInfo() {
        this.router.navigate([ARCHIVE_DOSSIER_URL, this.dossierId]);
    }

    private loadDossier() {
        this.loading = true;
        this._archiveDossierService
            .findById(this.dossierId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.dossier = res.data;
                if (this.isDestroyed) this.columns = this.columns.map((column) => ({ ...column, clickable: false }));
                this.breadcrumbs = [
                    { label: 'Tài liệu lưu trữ' },
                    { label: ARCHIVE_DATA_LABEL, routerLink: FONDS_URL },
                    { label: res.data.fondsCode, routerLink: fondsDossierUrl(res.data.fondsId) },
                    { label: res.data.fileCode },
                ];
            });
    }
}
