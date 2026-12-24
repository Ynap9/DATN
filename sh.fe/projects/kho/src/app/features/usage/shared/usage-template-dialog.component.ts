import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { IViewTemplate } from '@/models/template.model';
import { TemplateService } from '@/services/template.service';
import { TEMPLATE_KIND } from '@/shared/constants/digital-signature.constants';

export interface IUsageTemplateDialogData {
    message: string;
    // Chỉ cho chọn mẫu của một kiểu (TEMPLATE_KIND); bỏ trống thì mọi kiểu trừ mẫu bản sao
    kind?: number;
}

// Chọn mẫu chữ ký trước khi trình ký qua lô hệ thống; đóng trả templateId
@Component({
    selector: 'app-usage-template-dialog',
    imports: [SharedImports, AppSelectComponent],
    template: `
        <div class="kho-form flex flex-col gap-4">
            <p class="m-0 text-sm">{{ data.message }}</p>
            <app-select label="Mẫu chữ ký" [(ngModel)]="templateId" [options]="templates" optionLabel="name" optionValue="id" [required]="true" appendTo="body" />
        </div>
        <div class="mt-6 flex justify-end gap-2">
            <p-button label="Huỷ" severity="secondary" [outlined]="true" (onClick)="ref.close()" />
            <p-button label="Trình ký" icon="pi pi-pen-to-square" [disabled]="!templateId" (onClick)="ref.close(templateId)" />
        </div>
    `,
})
export class UsageTemplateDialogComponent extends BaseComponent {
    private readonly _templateService = inject(TemplateService);
    private readonly _destroyRef = inject(DestroyRef);
    readonly ref = inject(DynamicDialogRef);
    readonly data: IUsageTemplateDialogData = inject(DynamicDialogConfig).data;

    templates: IViewTemplate[] = [];
    templateId: number | null = null;

    override ngOnInit(): void {
        this._templateService
            .findPaging({ pageNumber: this.START_PAGE_NUMBER, pageSize: -1, keyword: '' })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.templates = res.data.items.filter((template) => (this.data.kind ? template.kind === this.data.kind : template.kind !== TEMPLATE_KIND.COPY));
                this.templateId = this.templates[0]?.id ?? null;
            });
    }
}
