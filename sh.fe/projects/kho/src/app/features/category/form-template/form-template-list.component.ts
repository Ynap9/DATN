import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { AppSelectComponent, BaseComponent, CellViewTypes, DataTable, IColumn, ITableEvent, PageHeader, SharedImports, TableEventTypes } from '@app/ui';
import { MenuItem } from 'primeng/api';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { IViewFormTemplate } from '@/models/form-template.model';
import { FormTemplateService } from '@/services/form-template.service';
import { SharedService } from '@/services/shared.service';
import { FORM_TEMPLATE_MODULES, FORM_TEMPLATE_SOURCES, FORM_TEMPLATE_URL } from '@/shared/constants/category.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';

const CENTER = 'text-align: center';

const FORM_TEMPLATE_ACTIONS = {
    VIEW: 'view',
    EDIT: 'edit',
} as const;

// Danh sách biểu mẫu: mẫu TT05 trước, kho soạn sau; không thêm / xoá vì bộ mẫu cố định theo nghiệp vụ
@Component({
    selector: 'app-form-template-list',
    imports: [SharedImports, DataTable, PageHeader, AppSelectComponent],
    templateUrl: './form-template-list.component.html',
})
export class FormTemplateListComponent extends BaseComponent {
    private readonly _formTemplateService = inject(FormTemplateService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_FORM_TEMPLATE_UPDATE);
    readonly breadcrumbs: MenuItem[] = [{ label: 'Danh mục' }, { label: 'Biểu mẫu' }];
    readonly sources = FORM_TEMPLATE_SOURCES;
    readonly modules = FORM_TEMPLATE_MODULES;

    keyword = new FormControl('', { nonNullable: true });
    source = new FormControl<number | null>(null);
    module = new FormControl<string | null>(null);
    templates: IViewFormTemplate[] = [];
    pageNumber = this.START_PAGE_NUMBER;
    pageSize = 20;
    override totalRecords = 0;

    readonly columns: IColumn<IViewFormTemplate>[] = [
        { header: 'Mã', field: 'code', clickable: true, cellStyle: 'font-weight: 600; white-space: nowrap' },
        { header: 'Tên biểu mẫu', field: 'name' },
        {
            header: 'Nguồn',
            field: 'source',
            cellViewType: CellViewTypes.BADGE,
            badge: (row) => {
                const source = FORM_TEMPLATE_SOURCES.find((item) => item.value === row.source);
                return { label: row.sourceName, tone: source?.tone ?? 'gray' };
            },
            headerContainerStyle: CENTER,
            cellStyle: CENTER,
        },
        { header: 'Nghiệp vụ', field: 'moduleName', cellStyle: 'white-space: nowrap' },
        { header: 'Căn cứ', field: 'basis', cellClass: 'text-muted-color' },
        { header: 'Cập nhật', field: 'modifiedDate', cellViewType: CellViewTypes.DATE, dateFormat: 'dd/MM/yyyy HH:mm', cellStyle: 'white-space: nowrap' },
        {
            header: 'Thao tác',
            cellViewType: CellViewTypes.ACTIONS,
            headerContainerStyle: 'width: 100px; text-align: center',
            actions: this.canUpdate
                ? [{ type: FORM_TEMPLATE_ACTIONS.EDIT, label: 'Sửa', icon: 'pi pi-pencil' }]
                : [{ type: FORM_TEMPLATE_ACTIONS.VIEW, label: 'Xem', icon: 'pi pi-eye' }],
        },
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges
            .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this._destroyRef))
            .subscribe(() => this.search());
        this.load();
    }

    load() {
        const source = this.source.value;
        const module = this.module.value;

        this.loading = true;
        this._formTemplateService
            .findPaging({ pageNumber: this.pageNumber, pageSize: this.pageSize, keyword: this.keyword.value, ...(source ? { source } : {}), ...(module ? { module } : {}) })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) {
                    this.templates = res.data.items;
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

    onAction(event: ITableEvent<IViewFormTemplate>) {
        if (event.type === FORM_TEMPLATE_ACTIONS.VIEW || event.type === FORM_TEMPLATE_ACTIONS.EDIT || event.type === TableEventTypes.CELL_CLICK) {
            this.router.navigate([FORM_TEMPLATE_URL, event.row!.code]);
        }
    }
}
