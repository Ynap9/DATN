import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MenuItem } from 'primeng/api';
import { CheckboxModule } from 'primeng/checkbox';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { TextareaModule } from 'primeng/textarea';
import { finalize, forkJoin, Subscription } from 'rxjs';
import { IViewRunProjectAiOcr } from '@/models/ai-ocr.model';
import { IViewProjectAiBudget } from '@/models/project-ai-budget.model';
import { IViewProjectAiConfig } from '@/models/project-ai-config.model';
import { IViewProjectPair } from '@/models/project.model';
import { AiModelService } from '@/services/ai-model.service';
import { AiOcrService } from '@/services/ai-ocr.service';
import { AiProviderService } from '@/services/ai-provider.service';
import { DocumentFieldService } from '@/services/document-field.service';
import { ProjectAiBudgetService } from '@/services/project-ai-budget.service';
import { ProjectAiConfigService } from '@/services/project-ai-config.service';
import { PromptTemplateService } from '@/services/prompt-template.service';
import { SharedService } from '@/services/shared.service';
import { BaseComponent } from '@/shared/base/base.component';
import { DataTable } from '@/shared/components/data-table/data-table.component';
import { PageHeader } from '@/shared/components/page-header/page-header.component';
import { ProjectPairPicker } from '@/shared/components/project-pair-picker/project-pair-picker.component';
import { StatusBadge } from '@/shared/components/status-badge/status-badge.component';
import { AI_PROTOCOL, AI_SCOPE } from '@/shared/constants/ai-provider.constants';
import { BACKGROUND_TASK_URL } from '@/shared/constants/background-task.constants';
import { CellViewTypes } from '@/shared/constants/data-table.constants';
import { METADATA_URL } from '@/shared/constants/document-type.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { AI_MODE, AI_MODE_OPTIONS, AI_OPTION_PAGE_SIZE, PAGE_SCOPE, PROJECT_AI_LIMITS, PROJECT_AI_VIEWER_ADMIN } from '@/shared/constants/project-ai-config.constants';
import { getProjectStatusBadge, PROJECT_STATUS } from '@/shared/constants/project.constants';
import { PROMPT_TEMPLATE_STATUS } from '@/shared/constants/prompt-template.constants';
import { SharedImports } from '@/shared/import.shared';
import { newRequestId } from '@/shared/utils/request-id';
import { IColumn } from '@/shared/models/data-table.models';
import { BudgetFormComponent } from './budget-form/budget-form.component';
import { FieldScopeCellComponent, IFieldScopeRow } from './field-scope-cell.component';
import { formatNumber } from './format-number';
import { OcrPreviewComponent } from './ocr-preview/ocr-preview.component';
import { OcrRunConfirmComponent } from './ocr-run-confirm/ocr-run-confirm.component';
import { buildPageRuleJson, emptyPageRule, FieldScopes, getPageRuleError, IPageRuleForm, parsePageRule } from './page-rule';

interface IModelOption {
    id: number;
    label: string;
    isLocal: boolean;
}

@Component({
    selector: 'app-project-ai-config',
    imports: [SharedImports, RouterLink, CheckboxModule, InputNumberModule, SelectModule, SelectButtonModule, TextareaModule, PageHeader, ProjectPairPicker, StatusBadge, DataTable],
    templateUrl: './project-ai-config.component.html',
})
export class ProjectAiConfigComponent extends BaseComponent {
    private readonly _projectAiConfigService = inject(ProjectAiConfigService);
    private readonly _projectAiBudgetService = inject(ProjectAiBudgetService);
    private readonly _aiModelService = inject(AiModelService);
    private readonly _aiOcrService = inject(AiOcrService);
    private readonly _aiProviderService = inject(AiProviderService);
    private readonly _promptTemplateService = inject(PromptTemplateService);
    private readonly _documentFieldService = inject(DocumentFieldService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly breadcrumbs: MenuItem[] = [{ label: 'AI' }, { label: 'Cấu hình OCR dự án' }];
    readonly viewerRoles = [PROJECT_AI_VIEWER_ADMIN];
    readonly modeOptions = AI_MODE_OPTIONS;
    readonly pageScopeOptions = [
        { value: false, label: 'Mọi trang' },
        { value: true, label: 'Chọn trang' },
    ];
    readonly limits = PROJECT_AI_LIMITS;
    readonly formatNumber = formatNumber;
    readonly metadataUrl = METADATA_URL;
    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_AI_PROJECT_CONFIG_UPDATE);
    readonly canPreview = this._sharedService.isGranted(PermissionConstants.FUNCTION_AI_OCR_PREVIEW);
    readonly canRunProject = this._sharedService.isGranted(PermissionConstants.FUNCTION_AI_OCR_RUN);
    readonly canViewTasks = this._sharedService.isGranted(PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW);
    readonly taskListUrl = BACKGROUND_TASK_URL;
    readonly fieldColumns: IColumn[] = [
        { header: 'Trường OCR', field: 'name', headerContainerStyle: 'width: 40%' },
        { header: 'Đọc trường này ở', key: 'scope', cellViewType: CellViewTypes.CUSTOM_COMP, customComponent: FieldScopeCellComponent },
    ];

    override form = new FormGroup({
        aiMode: new FormControl<string>(AI_MODE.LOCAL, { nonNullable: true }),
        primaryModelId: new FormControl<number | null>(null, Validators.required),
        fallbackModelId: new FormControl<number | null>(null),
        promptTemplateId: new FormControl<number | null>(null),
        parallelLimit: new FormControl<number>(PROJECT_AI_LIMITS.PARALLEL_DEFAULT, { nonNullable: true }),
        extraInstruction: new FormControl('', { nonNullable: true }),
        paramsOverrideJson: new FormControl('', { nonNullable: true }),
    });

    // null = picker chưa tải xong
    pairs: IViewProjectPair[] | null = null;
    pair: IViewProjectPair | null = null;
    config: IViewProjectAiConfig | null = null;
    budget: IViewProjectAiBudget | null = null;
    // false khi đang tải hoặc tải lỗi: không cho sửa để tránh ghi đè cấu hình bằng form trống
    isReady = false;
    pageRule: IPageRuleForm = emptyPageRule();
    pageRuleError: string | null = null;
    fieldRows: IFieldScopeRow[] = [];
    promptOptions: { id: number | null; label: string }[] = [];
    hasPublishedPrompt = false;
    saving = false;
    runningProject = false;
    // Tác vụ OCR cả dự án vừa tạo: hiện dải báo kèm link sang Tiến độ xử lý
    queuedTask: { projectId: number; backgroundTaskId: number; submissionCount: number } | null = null;
    private _models: IModelOption[] = [];
    private _loadSubscription?: Subscription;

    // Chế độ Nội bộ chỉ cho model của nhà cung cấp nội bộ (BE cũng chặn)
    get modelOptions() {
        return this.form.controls.aiMode.value === AI_MODE.LOCAL ? this._models.filter((model) => model.isLocal) : this._models;
    }

    get fallbackOptions() {
        return this.modelOptions.filter((model) => model.id !== this.form.controls.primaryModelId.value);
    }

    get budgetPercent() {
        const { tokenLimit, usedTokens } = this.budget!;
        return tokenLimit ? Math.min(100, (usedTokens / tokenLimit) * 100) : 100;
    }

    get previewBlockedReason() {
        if (!this.config) return 'Lưu cấu hình trước khi đọc thử';
        return this.budget?.isExhausted ? 'Dự án đã hết hạn mức token' : '';
    }

    // Dự án Đang nghiệm thu / Đã xong không cho OCR ghi vào dữ liệu (BE cũng chặn)
    get runProjectBlockedReason() {
        const status = this.pair?.status;
        if (status === PROJECT_STATUS.ACCEPTING || status === PROJECT_STATUS.DONE) return 'Dự án đang nghiệm thu hoặc đã xong, không OCR được';
        return this.budget?.isExhausted ? 'Dự án đã hết hạn mức token' : '';
    }

    get statusBadge() {
        return getProjectStatusBadge(this.pair!.status);
    }

    onPairChange(pair: IViewProjectPair | null) {
        this.pair = pair;
        this.load();
    }

    onModeChange() {
        const ids = this.modelOptions.map((model) => model.id);
        const { primaryModelId, fallbackModelId } = this.form.controls;
        if (primaryModelId.value && !ids.includes(primaryModelId.value)) primaryModelId.setValue(null);
        if (fallbackModelId.value && !ids.includes(fallbackModelId.value)) fallbackModelId.setValue(null);
    }

    onPrimaryChange() {
        const { primaryModelId, fallbackModelId } = this.form.controls;
        if (fallbackModelId.value === primaryModelId.value) fallbackModelId.setValue(null);
    }

    save() {
        const pair = this.pair!;
        this.pageRuleError = getPageRuleError(this.pageRule);
        if (this.isFormInvalid() || this.pageRuleError) return;

        const value = this.form.getRawValue();
        const scopes: FieldScopes = Object.fromEntries(this.fieldRows.map((row) => [row.key, row.scope]));
        this.saving = true;
        this._projectAiConfigService
            .save(pair.projectId, pair.documentTypeId, {
                aiMode: value.aiMode,
                primaryModelId: value.primaryModelId!,
                fallbackModelId: value.fallbackModelId,
                promptTemplateId: value.promptTemplateId,
                parallelLimit: value.parallelLimit,
                extraInstruction: value.extraInstruction.trim() || null,
                paramsOverrideJson: value.paramsOverrideJson.trim() || null,
                pageRuleJson: buildPageRuleJson(this.pageRule, scopes),
            })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, true, 'Đã lưu cấu hình OCR')) return;
                this.load();
            });
    }

    remove() {
        const pair = this.pair!;
        this.confirmDelete({ header: 'Xoá cấu hình OCR', message: `Xoá cấu hình OCR của loại tài liệu "${pair.documentTypeName}" trong dự án này?` }, () => {
            this._projectAiConfigService
                .remove(pair.projectId, pair.documentTypeId)
                .pipe(takeUntilDestroyed(this._destroyRef))
                .subscribe((res) => {
                    if (!this.isResponseSucceed(res, true, 'Đã xoá cấu hình OCR')) return;
                    this.load();
                });
        });
    }

    // Mỗi lượt đọc thử đều tốn token nên đóng dialog thì tải lại số đã dùng
    openPreview() {
        const pair = this.pair!;
        const ref = this._dialogService.open(OcrPreviewComponent, {
            header: 'Đọc thử một văn bản',
            width: '720px',
            modal: true,
            closable: true,
            data: { projectId: pair.projectId, documentTypeId: pair.documentTypeId, fields: this.fieldRows },
        });
        ref?.onClose.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.loadBudget());
    }

    // OCR mọi văn bản của dự án rồi ghi vào dữ liệu văn bản; có văn bản đã sửa thì hỏi Ghi đè / Bỏ qua / Huỷ
    runProject() {
        const pair = this.pair!;
        const requestId = newRequestId();
        this.confirmAction(
            {
                header: 'OCR cả dự án',
                message: `Đọc OCR mọi văn bản chưa ký số của dự án "${pair.projectName}" theo cấu hình từng loại tài liệu và ghi kết quả vào dữ liệu văn bản. Việc chạy nền, tốn token theo hạn mức dự án.`,
            },
            () => this.sendRunProject(pair.projectId, requestId, null),
        );
    }

    private sendRunProject(projectId: number, requestId: string, editedMode: string | null) {
        this.runningProject = true;
        this._aiOcrService
            .runProject(projectId, { requestId, editedMode })
            .pipe(
                finalize(() => (this.runningProject = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, true)) return;
                if (res.data.needsConfirmation) {
                    this.askEditedMode(projectId, requestId, res.data);
                    return;
                }
                this.queuedTask = { projectId, backgroundTaskId: res.data.backgroundTaskId!, submissionCount: res.data.submissionCount };
                this.messageSuccess(`Đã đưa OCR cả dự án vào hàng đợi (tác vụ #${res.data.backgroundTaskId})`);
            });
    }

    private askEditedMode(projectId: number, requestId: string, summary: IViewRunProjectAiOcr) {
        const ref = this._dialogService.open(OcrRunConfirmComponent, {
            header: 'Có văn bản đã sửa',
            width: '620px',
            modal: true,
            closable: true,
            data: summary,
        });
        ref?.onClose.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((mode?: string) => {
            if (mode) this.sendRunProject(projectId, requestId, mode);
        });
    }

    openBudgetForm() {
        const ref = this._dialogService.open(BudgetFormComponent, {
            header: 'Sửa hạn mức',
            width: '460px',
            modal: true,
            closable: true,
            data: { projectId: this.pair!.projectId, tokenLimit: this.budget!.tokenLimit },
        });
        ref?.onClose.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((isSaved) => {
            if (isSaved) this.loadBudget();
        });
    }

    // Chỉ tải lại số liệu hạn mức, giữ nguyên phần form đang sửa
    private loadBudget() {
        const pair = this.pair;
        if (!pair) return;
        this._projectAiBudgetService
            .findByProject(pair.projectId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (this.isResponseSucceed(res) && this.pair?.projectId === res.data.projectId) this.budget = res.data;
            });
    }

    // Tải lại toàn bộ dữ liệu của cặp; đổi cặp giữa chừng thì bỏ lượt tải cũ
    load() {
        this._loadSubscription?.unsubscribe();
        this.isReady = false;
        this.config = null;
        this.budget = null;
        this.pageRuleError = null;
        const pair = this.pair;
        if (!pair) return;

        this._loadSubscription = forkJoin({
            config: this._projectAiConfigService.findByPair(pair.projectId, pair.documentTypeId),
            budget: this._projectAiBudgetService.findByProject(pair.projectId),
            models: this._aiModelService.findPaging({ pageNumber: 1, pageSize: AI_OPTION_PAGE_SIZE, isActive: true }),
            providers: this._aiProviderService.findPaging({ pageNumber: 1, pageSize: AI_OPTION_PAGE_SIZE, isActive: true }),
            versions: this._promptTemplateService.findVersions(pair.documentTypeId),
            fields: this._documentFieldService.findPaging({ pageNumber: 1, pageSize: -1, documentTypeId: pair.documentTypeId }),
        })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe(({ config, budget, models, providers, versions, fields }) => {
                if (![config, budget, models, providers, versions, fields].every((res) => this.isResponseSucceed(res))) return;

                // sh.ai mới gọi được giao thức OpenAI tương thích
                const providerById = new Map(providers.data.items.map((provider) => [provider.id, provider]));
                this._models = models.data.items.flatMap((model) => {
                    const provider = providerById.get(model.providerId);
                    return provider?.protocol === AI_PROTOCOL.OPENAI_COMPAT
                        ? [{ id: model.id, label: `${model.displayName} · ${provider.name}`, isLocal: provider.scope === AI_SCOPE.LOCAL }]
                        : [];
                });

                const published = versions.data.find((version) => version.status === PROMPT_TEMPLATE_STATUS.PUBLISHED);
                this.hasPublishedPrompt = !!published;
                this.promptOptions = [{ id: null, label: published ? `Luôn dùng bản đang xuất bản (v${published.version})` : 'Luôn dùng bản đang xuất bản' }];
                if (published) this.promptOptions.push({ id: published.id, label: `Ghim bản v${published.version}` });

                this.config = config.data;
                this.budget = budget.data;
                const { form, scopes } = parsePageRule(config.data?.pageRuleJson ?? null);
                this.pageRule = form;
                this.fieldRows = fields.data.items
                    .filter((field) => field.isFieldOcr && field.fieldNameOcr)
                    .map((field) => ({ id: field.id, name: field.name, key: field.fieldNameOcr!, scope: scopes[field.fieldNameOcr!] ?? PAGE_SCOPE.ALL, isLocked: !this.canUpdate }));

                // Bản đã ghim không còn xuất bản thì quay về "luôn dùng bản đang xuất bản"
                const isPinnedUsable = this.promptOptions.some((option) => option.id === config.data?.promptTemplateId);
                this.form.reset({
                    aiMode: config.data?.aiMode ?? AI_MODE.LOCAL,
                    primaryModelId: config.data?.primaryModelId ?? null,
                    fallbackModelId: config.data?.fallbackModelId ?? null,
                    promptTemplateId: isPinnedUsable ? config.data!.promptTemplateId : null,
                    parallelLimit: config.data?.parallelLimit ?? PROJECT_AI_LIMITS.PARALLEL_DEFAULT,
                    extraInstruction: config.data?.extraInstruction ?? '',
                    paramsOverrideJson: config.data?.paramsOverrideJson ?? '',
                });
                if (this.canUpdate) this.form.enable();
                else this.form.disable();
                this.isReady = true;
            });
    }
}
