import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IDisposalListItem } from '@/models/disposal-list.model';
import { DisposalListService } from '@/services/disposal-list.service';
import { DISPOSAL_LEVEL, DISPOSAL_MAX_LENGTH } from '@/shared/constants/disposal.constants';

// Giữ lại dòng hết thời hạn (NĐ 113 Đ20.3): không đổi thời hạn, chỉ hiệu lực trong danh mục năm đó. Đóng trả true khi đã lưu
@Component({
    selector: 'app-disposal-retain-dialog',
    imports: [SharedImports, AppInputTextComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="mb-3 text-sm text-muted-color">{{ item.code }} · {{ item.title }}</div>
            <app-input-text
                label="Lý do"
                formControlName="reason"
                [required]="true"
                [maxlength]="'' + maxLength.REASON"
                [textarea]="true"
                [rows]="3"
            />
            <div class="mt-3 text-xs text-muted-color">{{ hint }}</div>
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" label="Giữ lại" [loading]="saving" />
            </div>
        </form>
    `,
})
export class DisposalRetainDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _disposalListService = inject(DisposalListService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly item: IDisposalListItem = inject(DynamicDialogConfig).data.item;
    readonly maxLength = DISPOSAL_MAX_LENGTH;
    readonly hint =
        this.item.level === DISPOSAL_LEVEL.DOCUMENT
            ? 'Tài liệu giữ nguyên thời hạn. Lần quét năm sau tài liệu lại vào danh mục để đánh giá lại; muốn giữ lâu dài thì Gia hạn.'
            : 'Hồ sơ về Đang lưu, thời hạn giữ nguyên. Lần quét năm sau hồ sơ lại vào danh mục để đánh giá lại; muốn giữ lâu dài thì Gia hạn.';
    saving = false;

    override form = new FormGroup({
        reason: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    });

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        this.form.controls.reason.setValue(this.form.controls.reason.value.trim());
        if (this.isFormInvalid()) return;
        this.saving = true;
        this._disposalListService
            .retain(this.item.id, this.form.controls.reason.value)
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã giữ lại')) this._ref.close(true);
            });
    }
}
