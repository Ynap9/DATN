import { Component, DestroyRef, HostListener, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { finalize } from 'rxjs';
import { IUpdateDocumentField, IViewDocumentTypeDetail } from '@/models/document-type.model';
import { DocumentTypeService } from '@/services/document-type.service';
import { SharedService } from '@/services/shared.service';
import { DOCUMENT_FIELD_DATA_TYPES, DOCUMENT_FIELD_SOURCE, DOCUMENT_FIELD_SOURCES, DOCUMENT_TYPE_URL } from '@/shared/constants/category.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { IHasUnsavedChanges } from '../../form-template/unsaved-changes.guard';
import { DocumentFieldInternalDialogComponent } from '../document-field-internal-dialog/document-field-internal-dialog.component';
import { DocumentTypeCopyDialogComponent } from '../document-type-copy-dialog/document-type-copy-dialog.component';
import {
    DocumentFieldAllowEditCellComponent,
    DocumentFieldLabelCellComponent,
    DocumentFieldSearchableCellComponent,
    DocumentFieldShowOnTableCellComponent,
} from './document-field-cells.component';
import { DocumentFieldRow } from './document-field-row';

const CENTER = 'text-align: center';
const FIELD_ACTIONS = {
    EDIT: 'edit',
    DELETE: 'delete',
} as const;

// Cấu hình trường của một loại văn bản: tên hiển thị, 3 cờ và thứ tự sửa tại chỗ rồi Lưu cả bảng một lần;
// trường nội bộ và chép cấu hình là hộp riêng, lưu ngay. Người chỉ có quyền xem thấy bảng chỉ đọc
@Component({
    selector: 'app-document-type-detail',
    imports: [SharedImports, DataTable, PageHeader],
    templateUrl: './document-type-detail.component.html',
})
export class DocumentTypeDetailComponent extends BaseComponent implements IHasUnsavedChanges {
    private readonly _documentTypeService = inject(DocumentTypeService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_DOCUMENT_TYPE_UPDATE);
    readonly documentTypeId = Number(this._activatedRoute.snapshot.paramMap.get('id'));

    documentType: IViewDocumentTypeDetail | null = null;
    breadcrumbs: MenuItem[] = [{ label: 'Danh mục' }, { label: 'Loại tài liệu', routerLink: DOCUMENT_TYPE_URL }];
    keyword = new FormControl('', { nonNullable: true });
    fields: DocumentFieldRow[] = [];
    visibleFields: DocumentFieldRow[] = [];
    saving = false;
    private _savedSnapshot = '';

    readonly columns: IColumn<DocumentFieldRow>[] = [
        { header: 'Mã trường', field: 'code', cellStyle: 'font-family: monospace; white-space: nowrap' },
        { header: 'Tên hiển thị', field: 'label', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: DocumentFieldLabelCellComponent, headerContainerStyle: 'min-width: 16rem' },
        { header: 'Kiểu', field: 'typeText', cellStyle: 'white-space: nowrap' },
        {
            header: 'Nguồn',
            field: 'source',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => {
                const source = DOCUMENT_FIELD_SOURCES.find((item) => item.value === row.source);
                return { label: source?.label ?? String(row.source), tone: source?.tone ?? 'gray' };
            },
            headerContainerStyle: CENTER,
            cellStyle: CENTER,
        },
        { header: 'Cho sửa', field: 'allowEdit', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: DocumentFieldAllowEditCellComponent, headerContainerStyle: CENTER },
        { header: 'Hiện trên bảng', field: 'showOnTable', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: DocumentFieldShowOnTableCellComponent, headerContainerStyle: CENTER },
        { header: 'Tìm kiếm', field: 'searchable', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: DocumentFieldSearchableCellComponent, headerContainerStyle: CENTER },
        ...(this.canUpdate
            ? [
                  {
                      header: 'Thao tác',
                      cellViewType: CellViewTypes.ACTIONS,
                      headerContainerStyle: 'width: 100px; text-align: center',
                      actions: [
                          { type: FIELD_ACTIONS.EDIT, label: 'Sửa', icon: 'pi pi-pencil', visible: (row: DocumentFieldRow) => row.source === DOCUMENT_FIELD_SOURCE.INTERNAL },
                          {
                              type: FIELD_ACTIONS.DELETE,
                              label: 'Xoá',
                              icon: 'pi pi-trash',
                              severity: 'danger' as const,
                              visible: (row: DocumentFieldRow) => row.source === DOCUMENT_FIELD_SOURCE.INTERNAL,
                          },
                      ],
                  },
              ]
            : []),
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.applyFilter());
        this.load();
    }

    get dirty() {
        return !!this.fields.length && this.snapshot() !== this._savedSnapshot;
    }

    get canReorder() {
        return this.canUpdate && !this.keyword.value.trim();
    }

    load() {
        this.loading = true;
        this._documentTypeService
            .findById(this.documentTypeId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: (res) => {
                    if (!this.isResponseSucceed(res)) {
                        this.router.navigate([DOCUMENT_TYPE_URL]);
                        return;
                    }
                    this.documentType = res.data;
                    this.breadcrumbs = [...this.breadcrumbs.slice(0, 2), { label: `${res.data.code} · ${res.data.name}` }];
                    this.fields = res.data.fields.map((field) => ({ ...field, typeText: this.typeText(field.dataType, field.codeGroup), readOnly: !this.canUpdate }));
                    this._savedSnapshot = this.snapshot();
                    this.applyFilter();
                },
                error: () => this.router.navigate([DOCUMENT_TYPE_URL]),
            });
    }

    save(afterSaved?: () => void) {
        if (this.fields.some((field) => !field.label.trim())) {
            this.messageWarning('Tên hiển thị của mọi trường không được để trống');
            return;
        }
        const body: IUpdateDocumentField[] = this.fields.map((field, index) => ({
            id: field.id,
            label: field.label.trim(),
            allowEdit: field.allowEdit,
            showOnTable: field.showOnTable,
            searchable: field.searchable,
            sortOrder: index + 1,
        }));
        this.saving = true;
        this._documentTypeService
            .updateFields(this.documentTypeId, body)
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lưu cấu hình trường')) {
                    this.load();
                    afterSaved?.();
                }
            });
    }

    onAction(event: ITableEvent<DocumentFieldRow>) {
        const field = event.row!;
        if (event.type === FIELD_ACTIONS.EDIT) {
            this.openInternalField(field);
        } else if (event.type === FIELD_ACTIONS.DELETE) {
            this.saveBeforeDialog(() =>
                this.confirmDelete({ header: 'Xoá trường nội bộ', message: `Xoá trường ${field.label} (${field.code}) khỏi loại văn bản này?`, acceptLabel: 'Xoá' }, () =>
                    this._documentTypeService
                        .deleteInternalField(field.id)
                        .pipe(takeUntilDestroyed(this._destroyRef))
                        .subscribe((res) => {
                            if (this.isResponseSucceed(res, true, 'Đã xoá trường nội bộ')) this.load();
                        }),
                ),
            );
        }
    }

    // Không truyền trường là thêm mới
    openInternalField(field?: DocumentFieldRow) {
        this.saveBeforeDialog(() =>
            this._dialogService
                .open(DocumentFieldInternalDialogComponent, {
                    header: field ? 'Sửa trường nội bộ' : 'Thêm trường nội bộ',
                    width: '36rem',
                    modal: true,
                    closable: true,
                    data: { documentTypeId: this.documentTypeId, documentTypeLabel: this.titleText(), field },
                })
                ?.onClose.subscribe((changed) => changed && this.load()),
        );
    }

    openCopy() {
        this.saveBeforeDialog(() =>
            this._dialogService
                .open(DocumentTypeCopyDialogComponent, {
                    header: 'Chép cấu hình từ loại khác',
                    width: '34rem',
                    modal: true,
                    closable: true,
                    data: { documentTypeId: this.documentTypeId, documentTypeLabel: this.titleText() },
                })
                ?.onClose.subscribe((changed) => changed && this.load()),
        );
    }

    titleText() {
        return this.documentType ? `${this.documentType.code} · ${this.documentType.name}` : '';
    }

    canDeactivate(): boolean | Promise<boolean> {
        if (!this.dirty) return true;
        return new Promise((resolve) =>
            this._confirmationService.confirm({
                header: 'Bỏ thay đổi?',
                message: 'Bảng trường có thay đổi chưa lưu. Rời trang sẽ bỏ các thay đổi này.',
                icon: 'pi pi-exclamation-triangle',
                closable: true,
                closeOnEscape: true,
                rejectButtonProps: { label: 'Ở lại', severity: 'secondary', outlined: true },
                acceptButtonProps: { label: 'Bỏ thay đổi', severity: 'danger' },
                accept: () => resolve(true),
                reject: () => resolve(false),
            }),
        );
    }

    // Đóng tab / tải lại trang khi còn thay đổi chưa lưu thì trình duyệt tự hỏi
    @HostListener('window:beforeunload', ['$event'])
    onBeforeUnload(event: BeforeUnloadEvent) {
        if (this.dirty) event.preventDefault();
    }

    // Hộp riêng lưu xong thì tải lại bảng, nên bảng còn sửa dở phải lưu trước, không thì mất thay đổi
    private saveBeforeDialog(open: () => void) {
        if (!this.dirty) {
            open();
            return;
        }
        this.confirmAction({ header: 'Lưu bảng trường trước?', message: 'Bảng trường có thay đổi chưa lưu. Lưu bảng rồi mới tiếp tục?' }, () => this.save(open));
    }

    // Lọc chỉ để xem, dòng vẫn là đối tượng của bảng đầy đủ nên sửa khi lọc vẫn giữ. Không lọc thì đưa đúng mảng gốc cho bảng,
    // vì kéo dòng đổi chỗ thẳng trong mảng bảng đang giữ; khi đang lọc thì không kéo
    private applyFilter() {
        const keyword = this.keyword.value.trim().toLowerCase();
        this.visibleFields = keyword
            ? this.fields.filter((field) => field.label.toLowerCase().includes(keyword) || field.code.toLowerCase().includes(keyword))
            : this.fields;
    }

    private typeText(dataType: number | null, codeGroup: string | null) {
        if (codeGroup) return `Danh mục ${codeGroup}`;
        return DOCUMENT_FIELD_DATA_TYPES.find((type) => type.value === dataType)?.label ?? '';
    }

    private snapshot() {
        return JSON.stringify(this.fields.map((field) => [field.id, field.label.trim(), field.allowEdit, field.showOnTable, field.searchable]));
    }
}
