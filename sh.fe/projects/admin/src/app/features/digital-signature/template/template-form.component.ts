import { NgClass } from '@angular/common';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { ShInputTextComponent } from '@sh/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IViewTemplate } from '@/models/template.model';
import { TemplateService } from '@/services/template.service';
import { BaseComponent } from '@/shared/base/base.component';
import { TEMPLATE_KIND, TEMPLATE_KINDS } from '@/shared/constants/digital-signature.constants';
import { SharedImports } from '@/shared/import.shared';

// Tạo mẫu (tên, mô tả, kiểu: chọn một lần, không đổi sau) hoặc đổi tên mẫu có sẵn
@Component({
    selector: 'app-template-form',
    imports: [SharedImports, ShInputTextComponent, NgClass],
    templateUrl: './template-form.component.html',
})
export class TemplateFormComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _templateService = inject(TemplateService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly template: IViewTemplate | undefined = this._config.data.template;
    readonly kinds = TEMPLATE_KINDS;
    readonly archiveKind = TEMPLATE_KIND.ARCHIVE;

    submitting = false;

    override form = new FormGroup({
        name: new FormControl(this.template?.name ?? '', { nonNullable: true, validators: [Validators.required] }),
        description: new FormControl(this.template?.description ?? '', { nonNullable: true }),
        kind: new FormControl<number>(TEMPLATE_KIND.ARCHIVE, { nonNullable: true }),
    });

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;

        const { name, description, kind } = this.form.getRawValue();
        this.submitting = true;

        if (this.template) {
            this._templateService
                .update(this.template.id, { name })
                .pipe(
                    finalize(() => (this.submitting = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => {
                    if (this.isResponseSucceed(res, true, 'Đã đổi tên mẫu')) {
                        this._ref.close(true);
                    }
                });
            return;
        }

        this._templateService
            .create({ name, description: description || null, kind })
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã tạo mẫu chữ ký')) {
                    this._ref.close({ id: res.data.id });
                }
            });
    }
}
