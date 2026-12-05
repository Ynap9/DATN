import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup } from '@angular/forms';
import { ShInputNumberComponent, ShInputTextComponent } from '@sh/ui';
import { CheckboxModule } from 'primeng/checkbox';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { finalize, Observable } from 'rxjs';
import { IAiModelDetail, IUpdateAiModel } from '@/models/ai-model.model';
import { AiModelService } from '@/services/ai-model.service';
import { BaseComponent } from '@/shared/base/base.component';
import {
    AI_CAPABILITY_OPTIONS,
    AI_MODEL_LIMITS,
    AI_PROTOCOL,
    AI_PROVIDER_ERROR_CODE,
    AI_PROVIDER_LIMITS,
    AI_REQUEST_TEMPLATE_PLACEHOLDERS,
} from '@/shared/constants/ai-provider.constants';
import { IBaseResponse, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { SharedImports } from '@/shared/import.shared';

const INVALID_REQUEST = 'Dữ liệu gửi lên không hợp lệ';

export interface IAiModelDialogData {
    providerId: number;
    providerProtocol: string;
    modelId?: number;
}

// Rỗng = hợp lệ (ô tuỳ chọn); có chữ thì phải là JSON object
function isJsonObjectOrEmpty(text: string) {
    if (!text.trim()) return true;
    try {
        const value = JSON.parse(text);
        return value !== null && typeof value === 'object' && !Array.isArray(value);
    } catch {
        return false;
    }
}

@Component({
    selector: 'app-ai-model-form',
    imports: [SharedImports, CheckboxModule, TextareaModule, ToggleSwitchModule, ShInputTextComponent, ShInputNumberComponent],
    templateUrl: './ai-model-form.component.html',
})
export class AiModelFormComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _data: IAiModelDialogData = inject(DynamicDialogConfig).data;
    private readonly _aiModelService = inject(AiModelService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly isEdit = !!this._data.modelId;
    // Chỉ HTTP tuỳ chỉnh tự mô tả cách gọi nên mới có mẫu request và mapping kết quả
    readonly isCustomHttp = this._data.providerProtocol === AI_PROTOCOL.CUSTOM_HTTP;
    readonly capabilityOptions = AI_CAPABILITY_OPTIONS;
    readonly placeholders = AI_REQUEST_TEMPLATE_PLACEHOLDERS.map((name) => `{{${name}}}`);
    readonly limits = AI_MODEL_LIMITS;
    readonly codeMax = AI_PROVIDER_LIMITS.CODE_MAX;

    loadingDetail = this.isEdit;
    submitting = false;
    submitted = false;

    override form = new FormGroup({
        code: new FormControl('', { nonNullable: true }),
        displayName: new FormControl('', { nonNullable: true }),
        remoteModelName: new FormControl('', { nonNullable: true }),
        capabilities: new FormControl<string[]>([], { nonNullable: true }),
        maxOutputTokens: new FormControl<number | null>(AI_MODEL_LIMITS.MAX_OUTPUT_TOKENS_DEFAULT),
        defaultParamsJson: new FormControl('', { nonNullable: true }),
        requestTemplateJson: new FormControl('', { nonNullable: true }),
        responseMappingJson: new FormControl('', { nonNullable: true }),
        isActive: new FormControl(true, { nonNullable: true }),
    });

    get errors() {
        if (!this.submitted) return {};
        const value = this.form.getRawValue();
        return {
            code: !this.isEdit && !value.code.trim() ? 'Nhập mã model' : null,
            displayName: !value.displayName.trim() ? 'Nhập tên hiển thị' : null,
            remoteModelName: !value.remoteModelName.trim() ? 'Nhập tên model gửi nhà cung cấp' : null,
            defaultParamsJson: isJsonObjectOrEmpty(value.defaultParamsJson) ? null : 'Tham số mặc định phải là JSON object hợp lệ',
            requestTemplateJson: !this.isCustomHttp
                ? null
                : !value.requestTemplateJson.trim()
                  ? 'Nhập mẫu request'
                  : isJsonObjectOrEmpty(value.requestTemplateJson)
                    ? null
                    : 'Mẫu request phải là JSON object hợp lệ',
            responseMappingJson: !this.isCustomHttp
                ? null
                : !value.responseMappingJson.trim()
                  ? 'Nhập mapping kết quả'
                  : isJsonObjectOrEmpty(value.responseMappingJson)
                    ? null
                    : 'Mapping kết quả phải là JSON object hợp lệ',
        };
    }

    override ngOnInit(): void {
        if (this.isEdit) {
            this.form.controls.code.disable();
            this.loadDetail();
        }
    }

    cancel() {
        this._ref.close();
    }

    onSubmit() {
        this.submitted = true;
        if (Object.values(this.errors).some((error) => !!error)) return;
        const value = this.form.getRawValue();
        const body: IUpdateAiModel = {
            displayName: value.displayName,
            remoteModelName: value.remoteModelName,
            capabilities: value.capabilities,
            maxOutputTokens: value.maxOutputTokens ?? AI_MODEL_LIMITS.MAX_OUTPUT_TOKENS_DEFAULT,
            defaultParamsJson: value.defaultParamsJson.trim() || null,
            requestTemplateJson: this.isCustomHttp ? value.requestTemplateJson : null,
            responseMappingJson: this.isCustomHttp ? value.responseMappingJson : null,
            isActive: value.isActive,
        };
        const request: Observable<IBaseResponse | IBaseResponseWithData<number>> = this.isEdit
            ? this._aiModelService.update(this._data.modelId!, body)
            : this._aiModelService.create({ ...body, providerId: this._data.providerId, code: value.code });

        this.submitting = true;
        request
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: (res) => {
                    if (this.isResponseSucceed(res, true, this.isEdit ? 'Đã lưu model' : 'Đã thêm model')) {
                        this._ref.close(true);
                    } else if (res.code === AI_PROVIDER_ERROR_CODE.MODEL_NOT_FOUND || res.code === AI_PROVIDER_ERROR_CODE.NOT_FOUND) {
                        this._ref.close(true);
                    }
                },
                error: (error: HttpErrorResponse) => error.status === 400 && this.messageError(INVALID_REQUEST),
            });
    }

    private loadDetail() {
        this._aiModelService
            .findById(this._data.modelId!)
            .pipe(
                finalize(() => (this.loadingDetail = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return this._ref.close(true);
                this.fillForm(res.data);
            });
    }

    private fillForm(detail: IAiModelDetail) {
        this.form.patchValue({
            code: detail.code,
            displayName: detail.displayName,
            remoteModelName: detail.remoteModelName,
            capabilities: detail.capabilities,
            maxOutputTokens: detail.maxOutputTokens,
            defaultParamsJson: detail.defaultParamsJson === '{}' ? '' : detail.defaultParamsJson,
            requestTemplateJson: detail.requestTemplateJson ?? '',
            responseMappingJson: detail.responseMappingJson ?? '',
            isActive: detail.isActive,
        });
    }
}
