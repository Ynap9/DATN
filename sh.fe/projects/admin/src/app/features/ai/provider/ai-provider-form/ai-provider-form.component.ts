import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup } from '@angular/forms';
import { ShInputNumberComponent, ShInputTextComponent, ShSelectComponent } from '@sh/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { SelectButtonModule } from 'primeng/selectbutton';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { finalize, Observable } from 'rxjs';
import { IAiProviderDetail, IUpdateAiProvider } from '@/models/ai-provider.model';
import { AiProviderService } from '@/services/ai-provider.service';
import { BaseComponent } from '@/shared/base/base.component';
import { AI_PROTOCOL, AI_PROTOCOL_OPTIONS, AI_PROVIDER_ERROR_CODE, AI_PROVIDER_LIMITS, AI_SCOPE, AI_SCOPE_OPTIONS } from '@/shared/constants/ai-provider.constants';
import { IBaseResponse, IBaseResponseWithData } from '@/shared/models/request-paging.base.models';
import { SharedImports } from '@/shared/import.shared';

const INVALID_REQUEST = 'Dữ liệu gửi lên không hợp lệ';

type HeaderRow = FormGroup<{ name: FormControl<string>; value: FormControl<string> }>;

@Component({
    selector: 'app-ai-provider-form',
    imports: [SharedImports, SelectButtonModule, ToggleSwitchModule, ShInputTextComponent, ShInputNumberComponent, ShSelectComponent],
    templateUrl: './ai-provider-form.component.html',
})
export class AiProviderFormComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _providerId: number | undefined = inject(DynamicDialogConfig).data.providerId;
    private readonly _aiProviderService = inject(AiProviderService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly isEdit = !!this._providerId;
    readonly limits = AI_PROVIDER_LIMITS;
    readonly protocolOptions = AI_PROTOCOL_OPTIONS;
    readonly scopeOptions = AI_SCOPE_OPTIONS.map((option) => ({ value: option.value, label: `${option.label} (${option.value})` }));

    loadingDetail = this.isEdit;
    submitting = false;
    submitted = false;
    // Đã có model thì BE không cho đổi giao thức (904)
    protocolLocked = false;

    override form = new FormGroup({
        code: new FormControl('', { nonNullable: true }),
        name: new FormControl('', { nonNullable: true }),
        protocol: new FormControl<string>(AI_PROTOCOL.OPENAI_COMPAT, { nonNullable: true }),
        scope: new FormControl<string>(AI_SCOPE.LOCAL, { nonNullable: true }),
        isActive: new FormControl(true, { nonNullable: true }),
        baseUrl: new FormControl('', { nonNullable: true }),
        apiKeyHeaderName: new FormControl('', { nonNullable: true }),
        apiKeyHeaderPrefix: new FormControl('', { nonNullable: true }),
        timeoutSeconds: new FormControl<number | null>(AI_PROVIDER_LIMITS.TIMEOUT_DEFAULT),
        maxConcurrency: new FormControl<number | null>(AI_PROVIDER_LIMITS.CONCURRENCY_DEFAULT),
        rateLimitPerMinute: new FormControl<number | null>(null),
        extraHeaders: new FormArray<HeaderRow>([]),
    });

    get headerRows() {
        return this.form.controls.extraHeaders;
    }

    get isCustomHttp() {
        return this.form.controls.protocol.value === AI_PROTOCOL.CUSTOM_HTTP;
    }

    // Ba giao thức có sẵn tự gắn key vào header cố định
    get autoKeyHeader() {
        return this.protocolOptions.find((option) => option.value === this.form.controls.protocol.value)?.keyHeader ?? '';
    }

    get requiredErrors() {
        if (!this.submitted) return {};
        const { code, name, baseUrl } = this.form.getRawValue();
        return {
            code: !this.isEdit && !code.trim() ? 'Nhập mã nhà cung cấp' : null,
            name: !name.trim() ? 'Nhập tên nhà cung cấp' : null,
            baseUrl: !baseUrl.trim() ? 'Nhập địa chỉ gọi' : null,
        };
    }

    override ngOnInit(): void {
        if (this.isEdit) {
            this.form.controls.code.disable();
            this.loadDetail();
        }
    }

    addHeader() {
        if (this.headerRows.length >= this.limits.EXTRA_HEADERS_MAX) return;
        this.headerRows.push(this.createHeaderRow('', ''));
    }

    removeHeader(index: number) {
        this.headerRows.removeAt(index);
    }

    cancel() {
        this._ref.close();
    }

    onSubmit() {
        this.submitted = true;
        if (Object.values(this.requiredErrors).some((error) => !!error)) return;
        const value = this.form.getRawValue();
        const headers = value.extraHeaders.filter((header) => header.name.trim() || header.value.trim());
        const body: IUpdateAiProvider = {
            name: value.name,
            protocol: value.protocol,
            baseUrl: value.baseUrl,
            scope: value.scope,
            apiKeyHeaderName: this.isCustomHttp ? value.apiKeyHeaderName || null : null,
            apiKeyHeaderPrefix: this.isCustomHttp ? value.apiKeyHeaderPrefix || null : null,
            timeoutSeconds: value.timeoutSeconds ?? AI_PROVIDER_LIMITS.TIMEOUT_DEFAULT,
            maxConcurrency: value.maxConcurrency ?? AI_PROVIDER_LIMITS.CONCURRENCY_DEFAULT,
            rateLimitPerMinute: value.rateLimitPerMinute || null,
            extraHeaders: headers.length ? Object.fromEntries(headers.map((header) => [header.name.trim(), header.value])) : null,
            isActive: value.isActive,
        };
        const request: Observable<IBaseResponse | IBaseResponseWithData<number>> = this.isEdit
            ? this._aiProviderService.update(this._providerId!, body)
            : this._aiProviderService.create({ ...body, code: value.code });

        this.submitting = true;
        request
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: (res) => {
                    if (!this.isResponseSucceed(res, true, this.isEdit ? 'Đã lưu nhà cung cấp' : 'Đã thêm nhà cung cấp, hãy đặt API key')) {
                        if (res.code === AI_PROVIDER_ERROR_CODE.NOT_FOUND) this._ref.close(this._providerId);
                        return;
                    }
                    this._ref.close(this.isEdit ? this._providerId : (res as IBaseResponseWithData<number>).data);
                },
                error: (error: HttpErrorResponse) => error.status === 400 && this.messageError(INVALID_REQUEST),
            });
    }

    private loadDetail() {
        this._aiProviderService
            .findById(this._providerId!)
            .pipe(
                finalize(() => (this.loadingDetail = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return this._ref.close(this._providerId);
                this.fillForm(res.data);
            });
    }

    private fillForm(detail: IAiProviderDetail) {
        this.protocolLocked = detail.modelCount > 0;
        this.form.patchValue({
            code: detail.code,
            name: detail.name,
            protocol: detail.protocol,
            scope: detail.scope,
            isActive: detail.isActive,
            baseUrl: detail.baseUrl,
            apiKeyHeaderName: detail.apiKeyHeaderName ?? '',
            apiKeyHeaderPrefix: detail.apiKeyHeaderPrefix ?? '',
            timeoutSeconds: detail.timeoutSeconds,
            maxConcurrency: detail.maxConcurrency,
            rateLimitPerMinute: detail.rateLimitPerMinute,
        });
        Object.entries(detail.extraHeaders ?? {}).forEach(([name, value]) => this.headerRows.push(this.createHeaderRow(name, value)));
    }

    private createHeaderRow(name: string, value: string): HeaderRow {
        return new FormGroup({ name: new FormControl(name, { nonNullable: true }), value: new FormControl(value, { nonNullable: true }) });
    }
}
