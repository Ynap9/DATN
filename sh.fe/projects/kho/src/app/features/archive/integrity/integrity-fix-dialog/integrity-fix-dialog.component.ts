import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IIntegrityCheckError } from '@/models/integrity-check.model';
import { IntegrityCheckService } from '@/services/integrity-check.service';
import { INTEGRITY_MAX_LENGTH } from '@/shared/constants/integrity-check.constants';

// Đánh dấu lỗi Đã khắc phục kèm ghi chú cách làm (Đ29.4g); hệ thống không tự sửa dữ liệu
@Component({
    selector: 'app-integrity-fix-dialog',
    imports: [SharedImports, AppInputTextComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <p class="mt-0 mb-4 text-sm">
                <b>{{ error.kindName }}</b> · hồ sơ {{ error.fileCode }}@if (error.fileName) {
                    · {{ error.fileName }}
                }
            </p>
            <p class="mt-0 mb-4 text-sm text-muted-color break-words">{{ error.message }}</p>
            <app-input-text label="Cách khắc phục" formControlName="note" [textarea]="true" [rows]="3" [required]="true" [maxlength]="'' + maxLength.FIX_NOTE"
                placeholder="Ví dụ: bổ sung trường qua màn sửa đặc tả, tải lại tệp từ nguồn dự phòng" />
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" icon="pi pi-check" label="Đã khắc phục" [loading]="submitting" />
            </div>
        </form>
    `,
})
export class IntegrityFixDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _integrityCheckService = inject(IntegrityCheckService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly error: IIntegrityCheckError = this._config.data.error;
    readonly maxLength = INTEGRITY_MAX_LENGTH;

    submitting = false;

    override form = new FormGroup({
        note: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    });

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;
        const note = this.form.getRawValue().note.trim();
        if (!note) {
            this.messageWarning('Nhập cách khắc phục');
            return;
        }
        this.submitting = true;
        this._integrityCheckService
            .markErrorFixed(this.error.id, note)
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã đánh dấu khắc phục')) this._ref.close(true);
            });
    }
}
