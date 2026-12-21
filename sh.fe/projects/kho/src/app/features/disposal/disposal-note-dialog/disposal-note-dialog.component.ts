import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IDisposalListItem } from '@/models/disposal-list.model';
import { DisposalListService } from '@/services/disposal-list.service';
import { DISPOSAL_MAX_LENGTH } from '@/shared/constants/disposal.constants';

// Ghi chú của dòng danh mục (TT05 Đ48.5: có tài liệu giấy / vật mang tin khác); để trống là xoá. Đóng trả true khi đã lưu
@Component({
    selector: 'app-disposal-note-dialog',
    imports: [SharedImports, AppInputTextComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="mb-3 text-sm text-muted-color">{{ item.code }} · {{ item.title }}</div>
            <app-input-text label="Ghi chú" formControlName="note" [maxlength]="'' + maxLength.NOTE" [textarea]="true" [rows]="3" />
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" icon="pi pi-save" label="Lưu" [loading]="saving" />
            </div>
        </form>
    `,
})
export class DisposalNoteDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _disposalListService = inject(DisposalListService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly item: IDisposalListItem = this._config.data.item;
    readonly maxLength = DISPOSAL_MAX_LENGTH;
    saving = false;

    override form = new FormGroup({
        note: new FormControl(this.item.note ?? '', { nonNullable: true }),
    });

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;
        this.saving = true;
        this._disposalListService
            .updateNote(this.item.id, (this.form.getRawValue().note ?? '').trim())
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lưu ghi chú')) this._ref.close(true);
            });
    }
}
