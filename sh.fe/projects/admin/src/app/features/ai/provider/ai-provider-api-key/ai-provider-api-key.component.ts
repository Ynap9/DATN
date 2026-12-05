import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { PasswordModule } from 'primeng/password';
import { finalize } from 'rxjs';
import { IAiProviderDetail } from '@/models/ai-provider.model';
import { AiProviderService } from '@/services/ai-provider.service';
import { BaseComponent } from '@/shared/base/base.component';
import { AI_PROTOCOL_OPTIONS, AI_PROVIDER_LIMITS } from '@/shared/constants/ai-provider.constants';
import { SharedImports } from '@/shared/import.shared';

const INVALID_REQUEST = 'Dữ liệu gửi lên không hợp lệ';

@Component({
    selector: 'app-ai-provider-api-key',
    imports: [SharedImports, PasswordModule],
    templateUrl: './ai-provider-api-key.component.html',
})
export class AiProviderApiKeyComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _providerId: number = inject(DynamicDialogConfig).data.providerId;
    private readonly _aiProviderService = inject(AiProviderService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly apiKeyMax = AI_PROVIDER_LIMITS.API_KEY_MAX;
    readonly apiKey = new FormControl('', { nonNullable: true });

    detail: IAiProviderDetail | null = null;
    submitting = false;
    submitted = false;

    // Giao thức có sẵn gắn key vào header cố định; HTTP tuỳ chỉnh theo header đã khai (không khai = không gửi key)
    get keyHeaderText() {
        if (!this.detail) return '';
        const protocolHeader = AI_PROTOCOL_OPTIONS.find((option) => option.value === this.detail!.protocol)?.keyHeader;
        if (protocolHeader) return `gắn tự động vào header ${protocolHeader}`;
        return this.detail.apiKeyHeaderName ? `gắn vào header ${this.detail.apiKeyHeaderName}` : 'chưa khai header API key, máy chủ sẽ không nhận key';
    }

    get apiKeyError() {
        if (!this.submitted) return null;
        const value = this.apiKey.value.trim();
        if (!value) return 'Nhập key mới';
        return /\s/.test(value) ? 'Key không chứa khoảng trắng hoặc xuống dòng' : null;
    }

    override ngOnInit(): void {
        this._aiProviderService
            .findById(this._providerId)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return this._ref.close(true);
                this.detail = res.data;
            });
    }

    cancel() {
        this._ref.close();
    }

    save() {
        this.submitted = true;
        if (this.apiKeyError) return;
        this.send(this.apiKey.value.trim(), 'Đã lưu API key');
    }

    confirmClear() {
        this.confirmDelete(
            { header: 'Xóa API key', message: `Xóa API key của ${this.detail?.name}? Mọi lượt gọi sau đó không gửi key.`, acceptLabel: 'Xóa key' },
            () => this.send(null, 'Đã xóa API key'),
        );
    }

    private send(apiKey: string | null, successMessage: string) {
        this.submitting = true;
        this._aiProviderService
            .updateApiKey(this._providerId, apiKey)
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe({
                next: (res) => this.isResponseSucceed(res, true, successMessage) && this._ref.close(true),
                error: (error: HttpErrorResponse) => error.status === 400 && this.messageError(INVALID_REQUEST),
            });
    }
}
