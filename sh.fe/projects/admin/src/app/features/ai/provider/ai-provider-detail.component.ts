import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MenuItem } from 'primeng/api';
import { TabsModule } from 'primeng/tabs';
import { finalize } from 'rxjs';
import { DownloadService } from '@/core/http/download.service';
import { IAiProviderDetail } from '@/models/ai-provider.model';
import { AiProviderService } from '@/services/ai-provider.service';
import { SharedService } from '@/services/shared.service';
import { BaseComponent } from '@/shared/base/base.component';
import { PageHeader } from '@/shared/components/page-header/page-header.component';
import { AI_PROVIDER_URL, AI_SCOPE } from '@/shared/constants/ai-provider.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { SharedImports } from '@/shared/import.shared';
import { getProtocolLabel, getScopeBadge } from './ai-provider-cells';
import { downloadAiProviderApiKey, openAiProviderApiKey, openAiProviderForm } from './ai-provider-dialogs';
import { AiModelTabComponent } from './ai-model-tab/ai-model-tab.component';

const DETAIL_TAB = {
    MODELS: 'models',
    HEADERS: 'headers',
} as const;

@Component({
    selector: 'app-ai-provider-detail',
    imports: [SharedImports, PageHeader, TabsModule, AiModelTabComponent],
    templateUrl: './ai-provider-detail.component.html',
})
export class AiProviderDetailComponent extends BaseComponent {
    private readonly _aiProviderService = inject(AiProviderService);
    private readonly _sharedService = inject(SharedService);
    private readonly _downloadService = inject(DownloadService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly tabs = DETAIL_TAB;
    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_AI_PROVIDER_UPDATE);
    readonly canDownloadApiKey = this._sharedService.isGranted(PermissionConstants.FUNCTION_AI_PROVIDER_DOWNLOAD_API_KEY);

    provider: IAiProviderDetail | null = null;
    breadcrumbs: MenuItem[] = [];
    activeTab: string = DETAIL_TAB.MODELS;

    get protocolLabel() {
        return getProtocolLabel(this.provider?.protocol ?? null);
    }

    get scopeLabel() {
        return this.provider ? getScopeBadge(this.provider.scope).label : '';
    }

    get isLocal() {
        return this.provider?.scope === AI_SCOPE.LOCAL;
    }

    get limitText() {
        if (!this.provider) return '';
        const rate = this.provider.rateLimitPerMinute ? `${this.provider.rateLimitPerMinute} / phút` : 'không giới hạn / phút';
        return `${this.provider.timeoutSeconds} giây · ${this.provider.maxConcurrency} đồng thời · ${rate}`;
    }

    get headerEntries() {
        return Object.entries(this.provider?.extraHeaders ?? {});
    }

    override ngOnInit(): void {
        this.loadProvider();
    }

    back() {
        this.router.navigate([AI_PROVIDER_URL]);
    }

    onTabChange(tab: string | number | undefined) {
        this.activeTab = String(tab);
    }

    openForm() {
        openAiProviderForm(this._dialogService, this.provider!.id)?.onClose.subscribe((savedId) => savedId && this.loadProvider());
    }

    openApiKey() {
        openAiProviderApiKey(this._dialogService, this.provider!.id)?.onClose.subscribe((changed) => changed && this.loadProvider());
    }

    downloadApiKey() {
        downloadAiProviderApiKey(this._downloadService, this._aiProviderService.apiKeyDownloadUrl(this.provider!.id))
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((error) => error && this.isResponseSucceed(error));
    }

    // Model thêm / xoá đổi số model của nhà cung cấp (khoá giao thức khi có model)
    onModelsChanged() {
        this.loadProvider();
    }

    // Nhà cung cấp không còn (901) thì về danh sách
    loadProvider() {
        const id = Number(this._activatedRoute.snapshot.paramMap.get('id'));
        this.loading = true;
        this._aiProviderService
            .findById(id)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return this.back();
                this.provider = res.data;
                this.breadcrumbs = [{ label: 'AI' }, { label: 'Nhà cung cấp AI', routerLink: AI_PROVIDER_URL }, { label: res.data.name }];
            });
    }
}
