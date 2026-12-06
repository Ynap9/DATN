import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IViewTemplate } from '@/models/template.model';
import { SharedService } from '@/services/shared.service';
import { TemplateService } from '@/services/template.service';
import { BaseComponent } from '@/shared/base/base.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { PageHeader } from '@/shared/components/page-header/page-header.component';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import { TEMPLATE_KIND, TEMPLATE_KINDS, TEMPLATE_URL } from '@/shared/constants/digital-signature.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { SharedImports } from '@/shared/import.shared';
import { IColumn, ITableEvent } from '@/shared/models/data-table.models';
import { TEMPLATE_OPEN_ACTION, TemplateBlocksCellComponent, TemplateNameCellComponent, TemplateRow } from './template-cells';
import { TemplateFormComponent } from './template-form.component';

const CENTER = 'text-align: center';

const TEMPLATE_ACTIONS = {
    RENAME: 'rename',
    DELETE: 'delete',
} as const;

@Component({
    selector: 'app-template-list',
    imports: [SharedImports, DataTable, PageHeader],
    templateUrl: './template-list.component.html',
})
export class TemplateListComponent extends BaseComponent {
    private readonly _templateService = inject(TemplateService);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _sharedService = inject(SharedService);

    readonly canCreate = this._sharedService.isGranted(PermissionConstants.FUNCTION_TEMPLATE_CREATE);
    private readonly _rowActions = [
        ...(this._sharedService.isGranted(PermissionConstants.FUNCTION_TEMPLATE_UPDATE) ? [{ type: TEMPLATE_ACTIONS.RENAME, label: 'Đổi tên', icon: 'pi pi-pencil' }] : []),
        ...(this._sharedService.isGranted(PermissionConstants.FUNCTION_TEMPLATE_DELETE) ? [{ type: TEMPLATE_ACTIONS.DELETE, label: 'Xóa', icon: 'pi pi-trash', severity: 'danger' as const }] : []),
    ];

    readonly breadcrumbs: MenuItem[] = [{ label: 'Ký số' }, { label: 'Mẫu chữ ký' }];
    readonly keyword = new FormControl('', { nonNullable: true });

    templates: TemplateRow[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 25;
    override totalRecords = 0;

    readonly columns: IColumn<TemplateRow>[] = [
        { header: 'Tên mẫu', field: 'name', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: TemplateNameCellComponent, headerContainerStyle: 'text-align: left', cellStyle: 'text-align: left; min-width: 260px' },
        { header: 'Kiểu', field: 'kindLabel', cellViewType: CellViewTypes.STATUS, statusSeverity: (row) => (row.kind === TEMPLATE_KIND.ARCHIVE ? 'info' : 'secondary'), headerContainerStyle: CENTER, cellStyle: `${CENTER}; white-space: nowrap` },
        { header: 'Khối chữ ký', field: 'stampImageUrl', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: TemplateBlocksCellComponent, headerContainerStyle: CENTER, cellStyle: CENTER },
        { header: 'Người tạo', field: 'createdByName', headerContainerStyle: CENTER, cellStyle: `${CENTER}; white-space: nowrap` },
        { header: 'Cập nhật', field: 'updatedDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy HH:mm', headerContainerStyle: CENTER, cellStyle: `${CENTER}; white-space: nowrap` },
        ...(this._rowActions.length ? [{ header: 'Thao tác', cellViewType: CellViewTypes.ACTIONS, headerContainerStyle: 'width: 100px; text-align: center', actions: this._rowActions }] : []),
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    load() {
        this.loading = true;
        this._templateService
            .findPaging({ pageNumber: this.pageNumber, pageSize: this.pageSize, keyword: this.keyword.value })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.templates = res.data.items.map((template) => ({
                        ...template,
                        kindLabel: TEMPLATE_KINDS.find((kind) => kind.value === template.kind)?.label ?? String(template.kind),
                        updatedDate: template.modifiedDate ?? template.createdDate,
                    }));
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

    onAction(event: ITableEvent<IViewTemplate>) {
        const template = event.row!;
        if (event.type === TEMPLATE_OPEN_ACTION) {
            this.router.navigate([TEMPLATE_URL, template.id]);
        } else if (event.type === TEMPLATE_ACTIONS.RENAME) {
            this.openForm(template);
        } else if (event.type === TEMPLATE_ACTIONS.DELETE) {
            this.confirmDeleteTemplate(template);
        }
    }

    // Tạo xong mở luôn màn cấu hình để đặt khối chữ ký
    openForm(template?: IViewTemplate) {
        this._dialogService
            .open(TemplateFormComponent, { header: template ? 'Đổi tên mẫu' : 'Thêm mẫu chữ ký', width: '34rem', modal: true, closable: true, data: { template } })
            ?.onClose.subscribe((result: { id: number } | boolean | undefined) => {
                if (typeof result === 'object') {
                    this.router.navigate([TEMPLATE_URL, result.id]);
                } else if (result) {
                    this.load();
                }
            });
    }

    private confirmDeleteTemplate(template: IViewTemplate) {
        this.confirmDelete({ header: 'Xóa mẫu chữ ký', message: `Xóa mẫu "${template.name}"? Các lần ký đang dùng mẫu này sẽ báo lỗi khi bắt đầu ký.` }, () => {
            this._templateService
                .delete(template.id)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã xóa mẫu chữ ký')) {
                        this.load();
                    }
                });
        });
    }
}
