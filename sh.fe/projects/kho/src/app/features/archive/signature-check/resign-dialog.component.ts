import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IViewTemplate } from '@/models/template.model';
import { ArchiveSignatureCheckService } from '@/services/archive-signature-check.service';
import { TemplateService } from '@/services/template.service';
import { TEMPLATE_KIND } from '@/shared/constants/digital-signature.constants';

// Hộp Ký lại: chọn mẫu rồi tạo lô ký cho các văn bản đã chọn; đóng trả id lô
@Component({
    selector: 'app-resign-dialog',
    imports: [SharedImports, AppSelectComponent],
    template: `
        <div class="kho-form flex flex-col gap-3">
            <app-select
                label="Mẫu chữ ký"
                [formControl]="templateId"
                [options]="templates"
                optionLabel="name"
                optionValue="id"
                [required]="true"
                appendTo="body"
            />
            <div class="text-sm text-muted-color">
                Tạo lô ký {{ documentIds.length | number }} văn bản rồi mở màn Ký số. Ký xong, tệp cũ được giữ ở lịch sử phiên bản của văn
                bản.
            </div>
            @if (error) {
                <div class="text-sm text-[var(--app-red)]">{{ error }}</div>
            }
        </div>
        <div class="mt-5 flex justify-end gap-2">
            <p-button label="Hủy" severity="secondary" [outlined]="true" [disabled]="creating" (onClick)="close()" />
            <p-button
                label="Mở màn Ký số"
                icon="pi pi-pen-to-square"
                [loading]="creating"
                [disabled]="templateId.invalid"
                (onClick)="create()"
            />
        </div>
    `,
})
export class ResignDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _signatureCheckService = inject(ArchiveSignatureCheckService);
    private readonly _templateService = inject(TemplateService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly documentIds: number[] = inject(DynamicDialogConfig).data.documentIds;

    templates: IViewTemplate[] = [];
    templateId = new FormControl<number | null>(null, Validators.required);
    creating = false;
    error: string | null = null;

    // Văn bản lưu trữ mặc định ký bằng mẫu TT05
    override ngOnInit(): void {
        this._templateService
            .findPaging({ pageNumber: this.START_PAGE_NUMBER, pageSize: -1, keyword: '' })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.templates = res.data.items;
                this.templateId.setValue(
                    (this.templates.find((template) => template.kind === TEMPLATE_KIND.ARCHIVE) ?? this.templates[0])?.id ?? null,
                );
            });
    }

    create() {
        if (!this.templateId.value) return;
        this.creating = true;
        this.error = null;
        this._signatureCheckService
            .createResignBatch({ documentIds: this.documentIds, templateId: this.templateId.value })
            .pipe(
                finalize(() => (this.creating = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, false)) this._ref.close(res.data.signingBatchId);
                else this.error = res.message;
            });
    }

    close() {
        this._ref.close();
    }
}
