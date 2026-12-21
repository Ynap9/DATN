import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { IViewTemplate } from '@/models/template.model';
import { TemplateService } from '@/services/template.service';

export interface IUsageTemplateDialogData {
    message: string;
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
                this.templates = res.data.items;
                this.templateId = this.templates[0]?.id ?? null;
            });
    }
}
