import { Component, DestroyRef, inject, input, output } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { ShSelectComponent } from '@sh/ui';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, finalize } from 'rxjs';
import { IViewAiModel } from '@/models/ai-model.model';
import { IAiProviderDetail } from '@/models/ai-provider.model';
import { AiModelService } from '@/services/ai-model.service';
import { SharedService } from '@/services/shared.service';
import { BaseComponent } from '@/shared/base/base.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { AI_ACTIVE_OPTIONS, AI_CAPABILITY_OPTIONS, AI_MODEL_PAGE_SIZE } from '@/shared/constants/ai-provider.constants';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { IColumn, ITableAction, ITableEvent } from '@/shared/models/data-table.models';
import { SharedImports } from '@/shared/import.shared';
import { AiModelCapabilityCellComponent, AiModelNameCellComponent, getActiveBadge } from '../ai-provider-cells';
import { AiModelFormComponent } from '../ai-model-form/ai-model-form.component';

const SEARCH_DEBOUNCE_MS = 400;

const AI_MODEL_ACTIONS = {
    EDIT: 'edit',
    DELETE: 'delete',
} as const;

// Tab "Model" của chi tiết nhà cung cấp: lọc, thêm / sửa / xoá model (cần quyền sửa nhà cung cấp)
@Component({
    selector: 'app-ai-model-tab',
    imports: [SharedImports, DataTable, ShSelectComponent, IconFieldModule, InputIconModule],
    templateUrl: './ai-model-tab.component.html',
})
export class AiModelTabComponent extends BaseComponent {
    private readonly _aiModelService = inject(AiModelService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly provider = input.required<IAiProviderDetail>();
    // Thêm / xoá model đổi số model và khoá giao thức của nhà cung cấp
    readonly changed = output<void>();

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_AI_PROVIDER_UPDATE);
    readonly pageSize = AI_MODEL_PAGE_SIZE;
    readonly capabilityOptions = [{ value: '', label: 'Khả năng: Tất cả' }, ...AI_CAPABILITY_OPTIONS];
    readonly activeOptions = [{ value: '', label: 'Trạng thái: Tất cả' }, ...AI_ACTIVE_OPTIONS];
    readonly keyword = new FormControl('', { nonNullable: true });

    capability = '';
    isActive = '';
    pageNumber = this.START_PAGE_NUMBER;
    rows: IViewAiModel[] = [];
    override totalRecords = 0;

    private readonly _actions: ITableAction[] = [
        { type: AI_MODEL_ACTIONS.EDIT, label: 'Sửa', icon: 'pi pi-pencil' },
        { type: AI_MODEL_ACTIONS.DELETE, label: 'Xóa', icon: 'pi pi-trash', severity: 'danger' },
    ];

    readonly columns: IColumn<IViewAiModel>[] = [
        { header: 'Model', key: 'displayName', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: AiModelNameCellComponent },
        { header: 'Tên gửi nhà cung cấp', field: 'remoteModelName', cellStyle: 'font-family: ui-monospace, Consolas, monospace; font-size: 12.5px' },
        { header: 'Khả năng', key: 'capabilities', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: AiModelCapabilityCellComponent },
        {
            header: 'Token đầu ra tối đa',
            field: 'maxOutputTokens',
            cellViewType: CellViewTypes.NUMBER,
            headerContainerStyle: 'text-align: right',
            cellStyle: 'text-align: right',
        },
        { header: 'Trạng thái', key: 'isActive', cellViewType: CellViewTypes.BADGE, badge: (row) => getActiveBadge(row.isActive) },
        ...(this.canUpdate
            ? [{ header: 'Thao tác', cellViewType: CellViewTypes.ACTIONS, headerContainerStyle: 'width: 100px; text-align: center', cellStyle: 'text-align: center', actions: this._actions }]
            : []),
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges.pipe(debounceTime(SEARCH_DEBOUNCE_MS), takeUntilDestroyed(this._destroyRef)).subscribe(() => this.reloadFirstPage());
        this.loadPage();
    }

    // sh-select phát lại giá trị lúc khởi tạo nên so với giá trị đang lọc
    onFilterChange(name: 'capability' | 'isActive', value: string | null) {
        if ((value ?? '') === this[name]) return;
        this[name] = value ?? '';
        this.reloadFirstPage();
    }

    onPageChange(event: PaginatorState) {
        this.pageNumber = (event.page ?? 0) + 1;
        this.loadPage();
    }

    loadPage() {
        this.loading = true;
        this._aiModelService
            .findPaging({
                providerId: this.provider().id,
                keyword: this.keyword.value.trim(),
                capability: this.capability,
                isActive: this.isActive === '' ? null : this.isActive === 'true',
                pageNumber: this.pageNumber,
                pageSize: this.pageSize,
            })
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.rows = res.data.items;
                this.totalRecords = res.data.totalItems;
            });
    }

    openForm(model?: IViewAiModel) {
        const provider = this.provider();
        this._dialogService
            .open(AiModelFormComponent, {
                header: `${model ? 'Sửa model' : 'Thêm model'} · ${provider.name}`,
                width: '1080px',
                modal: true,
                closable: true,
                data: { providerId: provider.id, providerProtocol: provider.protocol, modelId: model?.id },
            })
            ?.onClose.subscribe((saved) => {
                if (!saved) return;
                this.loadPage();
                if (!model) this.changed.emit();
            });
    }

    onAction(event: ITableEvent<IViewAiModel>) {
        if (event.type === AI_MODEL_ACTIONS.EDIT) {
            this.openForm(event.row);
        } else if (event.type === AI_MODEL_ACTIONS.DELETE) {
            this.confirmRemove(event.row!);
        }
    }

    // Model đang được dự án dùng thì BE trả 917, toast nguyên câu của BE
    private confirmRemove(model: IViewAiModel) {
        this.confirmDelete({ header: 'Xóa model', message: `Xóa model ${model.displayName} (${model.code})?` }, () => {
            this._aiModelService
                .remove(model.id)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (!this.isResponseSucceed(res, true, `Đã xóa model ${model.displayName}`)) return;
                    if (this.rows.length === 1 && this.pageNumber > this.START_PAGE_NUMBER) {
                        this.pageNumber--;
                    }
                    this.loadPage();
                    this.changed.emit();
                });
        });
    }

    private reloadFirstPage() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.loadPage();
    }
}
