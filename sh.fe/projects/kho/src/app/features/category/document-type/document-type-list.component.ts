import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IViewDocumentTypeListItem } from '@/models/document-type.model';
import { DocumentTypeService } from '@/services/document-type.service';
import { DOCUMENT_TYPE_URL } from '@/shared/constants/category.constants';

const RIGHT = 'text-align: right';
const VIEW_ACTION = 'view';

type DocumentTypeRow = IViewDocumentTypeListItem & { fieldText: string };

// 32 loại văn bản có sẵn theo bảng mã typeName: không thêm / xoá, bấm dòng mở cấu hình trường
@Component({
    selector: 'app-document-type-list',
    imports: [SharedImports, DataTable, PageHeader],
    templateUrl: './document-type-list.component.html',
})
export class DocumentTypeListComponent extends BaseComponent {
    private readonly _documentTypeService = inject(DocumentTypeService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly breadcrumbs: MenuItem[] = [{ label: 'Danh mục' }, { label: 'Loại tài liệu' }];

    keyword = new FormControl('', { nonNullable: true });
    documentTypes: DocumentTypeRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 50;
    override totalRecords = 0;

    readonly columns: IColumn<DocumentTypeRow>[] = [
        { header: 'Mã', field: 'code', clickable: true, headerContainerStyle: 'width: 80px', cellStyle: 'font-weight: 600' },
        { header: 'Tên loại văn bản', field: 'name', clickable: true },
        { header: 'Trường (TT05 + nội bộ)', field: 'fieldText', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        { header: 'Cho sửa', field: 'allowEditCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        { header: 'Tìm kiếm', field: 'searchableCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        { header: 'Văn bản', field: 'documentCount', headerContainerStyle: RIGHT, cellStyle: RIGHT },
        {
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 90px; text-align: center',
            actions: [{ type: VIEW_ACTION, label: 'Xem', icon: 'pi pi-eye' }],
        },
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    load() {
        this.loading = true;
        this._documentTypeService
            .findPaging({ pageNumber: this.pageNumber, pageSize: this.pageSize, keyword: this.keyword.value.trim() })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.documentTypes = res.data.items.map((item) => ({ ...item, fieldText: `${item.tt05FieldCount} + ${item.internalFieldCount}` }));
                    this.totalRecords = res.data.totalItems;
                }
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

    onAction(event: ITableEvent<DocumentTypeRow>) {
        if (event.type === VIEW_ACTION || event.type === TableEventTypes.CELL_CLICK) {
            this.router.navigate([DOCUMENT_TYPE_URL, event.row!.id]);
        }
    }
}
