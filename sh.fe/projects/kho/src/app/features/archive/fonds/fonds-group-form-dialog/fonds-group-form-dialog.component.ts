import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { FondsService } from '@/services/fonds.service';
import { FONDS_MAX_LENGTH } from '@/shared/constants/archive.constants';
import { refreshInvalidControls } from '../fonds-form.utils';

// Thêm nhóm (lớn khi không có nhóm cha, con khi có) hoặc đổi tên nhóm; số nhóm BE tự đánh theo thứ tự
@Component({
    selector: 'app-fonds-group-form-dialog',
    imports: [SharedImports, AppInputTextComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            @if (parentLabel) {
                <p class="mb-4 text-sm text-muted-color">Nhóm con của <b>{{ parentLabel }}</b></p>
            }
            <app-input-text label="Tên nhóm" formControlName="name" [maxlength]="'' + nameMaxLength" [required]="true" />
            <div class="flex justify-end gap-2 mt-6">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" label="Lưu" [loading]="submitting" />
            </div>
        </form>
    `,
})
export class FondsGroupFormDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _fondsService = inject(FondsService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly fondsId: number = this._config.data.fondsId;
    // Có groupId là đổi tên; không có thì thêm vào parentId (null là nhóm lớn)
    readonly groupId: number | undefined = this._config.data.groupId;
    readonly parentId: number | null = this._config.data.parentId ?? null;
    readonly parentLabel: string | undefined = this._config.data.parentLabel;
    readonly nameMaxLength = FONDS_MAX_LENGTH.GROUP_NAME;

    submitting = false;

    override form = new FormGroup({
        name: new FormControl<string>(this._config.data.name ?? '', { nonNullable: true, validators: [Validators.required] }),
    });

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) {
            refreshInvalidControls(this.form);
            return;
        }
        const name = this.form.getRawValue().name.trim();
        const request = this.groupId ? this._fondsService.updateGroup(this.groupId, name) : this._fondsService.createGroup(this.fondsId, this.parentId, name);

        this.submitting = true;
        request
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, this.groupId ? 'Đã đổi tên nhóm' : 'Đã thêm nhóm')) this._ref.close(true);
            });
    }
}
