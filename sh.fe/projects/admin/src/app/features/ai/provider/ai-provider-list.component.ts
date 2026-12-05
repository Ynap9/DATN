import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { ShSelectComponent } from '@sh/ui';
import { MenuItem } from 'primeng/api';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { PaginatorState } from 'primeng/paginator';
import { debounceTime, finalize } from 'rxjs';
import { DownloadService } from '@/core/http/download.service';
import { IViewAiProvider } from '@/models/ai-provider.model';
import { AiProviderService } from '@/services/ai-provider.service';
import { SharedService } from '@/services/shared.service';
import { BaseComponent } from '@/shared/base/base.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { PageHeader } from '@/shared/components/page-header/page-header.component';
import { AI_ACTIVE_OPTIONS, AI_PROTOCOL_OPTIONS, AI_PROVIDER_PAGE_SIZE, AI_PROVIDER_URL, AI_SCOPE_OPTIONS } from '@/shared/constants/ai-provider.constants';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { IColumn, ITableAction, ITableEvent } from '@/shared/models/data-table.models';
import { SharedImports } from '@/shared/import.shared';
import { AiProviderKeyCellComponent, AiProviderNameCellComponent, getActiveBadge, getProtocolLabel, getScopeBadge } from './ai-provider-cells';
import { downloadAiProviderApiKey, openAiProviderApiKey, openAiProviderForm } from './ai-provider-dialogs';

const SEARCH_DEBOUNCE_MS = 400;

const AI_PROVIDER_ACTIONS = {
    VIEW: 'view',
    EDIT: 'edit',
    API_KEY: 'apiKey',
    DOWNLOAD_API_KEY: 'downloadApiKey',
    DELETE: 'delete',
} as const;

type AiProviderRow = IViewAiProvider & { protocolLabel: string };

@Component({
    selector: 'app-ai-provider-list',
    imports: [SharedImports, DataTable, PageHeader, ShSelectComponent, IconFieldModule, InputIconModule],
    templateUrl: './ai-provider-list.component.html',
})
export class AiProviderListComponent extends BaseComponent {
    private readonly _aiProviderService = inject(AiProviderService);
    private readonly _sharedService = inject(SharedService);
    private readonly _downloadService = inject(DownloadService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly breadcrumbs: MenuItem[] = [{ label: 'AI' }, { label: 'Nhà cung cấp AI' }];
    readonly pageSize = AI_PROVIDER_PAGE_SIZE;
    readonly protocolOptions = [{ value: '', label: 'Giao thức: Tất cả' }, ...AI_PROTOCOL_OPTIONS];
    readonly scopeOptions = [{ value: '', label: 'Phạm vi: Tất cả' }, ...AI_SCOPE_OPTIONS];
    readonly activeOptions = [{ value: '', label: 'Trạng thái: Tất cả' }, ...AI_ACTIVE_OPTIONS];
    readonly keyword = new FormControl('', { nonNullable: true });

    readonly canCreate = this._sharedService.isGranted(PermissionConstants.FUNCTION_AI_PROVIDER_CREATE);
    private readonly _canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_AI_PROVIDER_UPDATE);
    private readonly _canDelete = this._sharedService.isGranted(PermissionConstants.FUNCTION_AI_PROVIDER_DELETE);
    private readonly _canDownloadApiKey = this._sharedService.isGranted(PermissionConstants.FUNCTION_AI_PROVIDER_DOWNLOAD_API_KEY);

    protocol = '';
    scope = '';
    isActive = '';
    pageNumber = this.START_PAGE_NUMBER;
    rows: AiProviderRow[] = [];
    override totalRecords = 0;

    private readonly _actions: ITableAction[] = [
        { type: AI_PROVIDER_ACTIONS.VIEW, label: 'Xem model', icon: 'pi pi-eye' },
        ...(this._canUpdate
            ? [
                  { type: AI_PROVIDER_ACTIONS.EDIT, label: 'Sửa', icon: 'pi pi-pencil' },
                  { type: AI_PROVIDER_ACTIONS.API_KEY, label: 'Đặt / đổi API key', icon: 'pi pi-key' },
              ]
            : []),
        ...(this._canDownloadApiKey
            ? [{ type: AI_PROVIDER_ACTIONS.DOWNLOAD_API_KEY, label: 'Tải file API key', icon: 'pi pi-download', visible: (row: AiProviderRow) => row.hasApiKey }]
            : []),
        ...(this._canDelete ? [{ type: AI_PROVIDER_ACTIONS.DELETE, label: 'Xóa', icon: 'pi pi-trash', severity: 'danger' as const }] : []),
    ];

    readonly columns: IColumn<AiProviderRow>[] = [
        { header: 'Nhà cung cấp', key: 'name', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: AiProviderNameCellComponent },
        { header: 'Giao thức', field: 'protocolLabel', cellStyle: 'white-space: nowrap' },
        { header: 'Địa chỉ gọi', field: 'baseUrl', cellStyle: 'font-family: ui-monospace, Consolas, monospace; font-size: 12.5px' },
        { header: 'Phạm vi', key: 'scope', cellViewType: CellViewTypes.BADGE, badge: (row) => getScopeBadge(row.scope) },
        { header: 'API key', key: 'apiKey', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: AiProviderKeyCellComponent },
        { header: 'Model', field: 'modelCount', cellViewType: CellViewTypes.NUMBER, headerContainerStyle: 'text-align: right', cellStyle: 'text-align: right' },
        { header: 'Trạng thái', key: 'isActive', cellViewType: CellViewTypes.BADGE, badge: (row) => getActiveBadge(row.isActive) },
        { header: 'Thao tác', cellViewType: CellViewTypes.ACTIONS, headerContainerStyle: 'width: 100px; text-align: center', cellStyle: 'text-align: center', actions: this._actions },
    ];

    override ngOnInit(): void {
        this.keyword.valueChanges.pipe(debounceTime(SEARCH_DEBOUNCE_MS), takeUntilDestroyed(this._destroyRef)).subscribe(() => this.reloadFirstPage());
        this.loadPage();
    }

    // sh-select phát lại giá trị lúc khởi tạo nên so với giá trị đang lọc
    onFilterChange(name: 'protocol' | 'scope' | 'isActive', value: string | null) {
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
        this._aiProviderService
            .findPaging({
                keyword: this.keyword.value.trim(),
                protocol: this.protocol,
                scope: this.scope,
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
                this.rows = res.data.items.map((provider) => ({ ...provider, protocolLabel: getProtocolLabel(provider.protocol) }));
                this.totalRecords = res.data.totalItems;
            });
    }

    // Tạo xong mở ngay dialog API key: key không gửi kèm lúc tạo
    openForm(provider?: IViewAiProvider) {
        openAiProviderForm(this._dialogService, provider?.id)?.onClose.subscribe((savedId?: number) => {
            if (!savedId) return;
            this.loadPage();
            if (!provider) {
                this.openApiKey(savedId);
            }
        });
    }

    onAction(event: ITableEvent<AiProviderRow>) {
        const provider = event.row!;
        switch (event.type) {
            case AI_PROVIDER_ACTIONS.VIEW:
                this.router.navigate([AI_PROVIDER_URL, provider.id]);
                break;
            case AI_PROVIDER_ACTIONS.EDIT:
                this.openForm(provider);
                break;
            case AI_PROVIDER_ACTIONS.API_KEY:
                this.openApiKey(provider.id);
                break;
            case AI_PROVIDER_ACTIONS.DOWNLOAD_API_KEY:
                this.downloadApiKey(provider.id);
                break;
            case AI_PROVIDER_ACTIONS.DELETE:
                this.confirmRemove(provider);
                break;
        }
    }

    private downloadApiKey(providerId: number) {
        downloadAiProviderApiKey(this._downloadService, this._aiProviderService.apiKeyDownloadUrl(providerId))
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((error) => error && this.isResponseSucceed(error));
    }

    private openApiKey(providerId: number) {
        openAiProviderApiKey(this._dialogService, providerId)?.onClose.subscribe((changed) => changed && this.loadPage());
    }

    // Còn model thì BE trả 903, toast nguyên câu của BE
    private confirmRemove(provider: IViewAiProvider) {
        this.confirmDelete({ header: 'Xóa nhà cung cấp AI', message: `Xóa nhà cung cấp ${provider.name}? API key đã lưu bị xóa theo.` }, () => {
            this._aiProviderService
                .remove(provider.id)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (!this.isResponseSucceed(res, true, `Đã xóa nhà cung cấp ${provider.name}`)) return;
                    if (this.rows.length === 1 && this.pageNumber > this.START_PAGE_NUMBER) {
                        this.pageNumber--;
                    }
                    this.loadPage();
                });
        });
    }

    private reloadFirstPage() {
        this.pageNumber = this.START_PAGE_NUMBER;
        this.loadPage();
    }
}
