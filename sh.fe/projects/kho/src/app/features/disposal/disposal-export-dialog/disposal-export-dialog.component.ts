import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, AppSelectComponent, BaseComponent, SharedImports, Utils } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { DisposalListService } from '@/services/disposal-list.service';
import { DISPOSAL_MAX_LENGTH } from '@/shared/constants/disposal.constants';
import { readErrorResponse } from '@/shared/utils/file-response';

// Kết xuất danh mục hết giá trị của một năm ra DOCX mẫu DM_HETGT (TT05 Đ48.4a): chỉ dòng Xem xét hủy; số ký hiệu và địa danh in ở đầu
// văn bản, không lưu lại; ngày lập là ngày kết xuất
@Component({
    selector: 'app-disposal-export-dialog',
    imports: [SharedImports, AppSelectComponent, AppInputTextComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="flex flex-col gap-4">
                <app-select label="Danh mục năm" formControlName="year" [options]="years" optionLabel="label" optionValue="value" [required]="true" />
                <app-input-text label="Số, ký hiệu" formControlName="symbolNo" [required]="true" [maxlength]="'' + maxLength.SYMBOL_NO" />
                <app-input-text label="Địa danh" formControlName="placeName" [required]="true" [maxlength]="'' + maxLength.PLACE_NAME" />
            </div>
            <p class="mb-0 mt-3 text-sm text-muted-color">Mẫu DM_HETGT · TT05 Đ48.4 · chỉ gồm hồ sơ, tài liệu đang Xem xét hủy.</p>
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" icon="pi pi-download" label="Tải DOCX" [loading]="saving" />
            </div>
        </form>
    `,
})
export class DisposalExportDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _disposalListService = inject(DisposalListService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly years: { value: number; label: string }[] = (this._config.data.years as number[]).map((year) => ({ value: year, label: `${year}` }));
    readonly maxLength = DISPOSAL_MAX_LENGTH;
    saving = false;

    override form = new FormGroup({
        year: new FormControl<number>(this._config.data.year, { nonNullable: true, validators: [Validators.required] }),
        symbolNo: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        placeName: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    });

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        this.saving = true;
        this._disposalListService
            .export({ year: value.year, symbolNo: value.symbolNo.trim(), placeName: value.placeName.trim() })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(async (response) => {
                const error = await readErrorResponse(response);
                if (error) {
                    this.isResponseSucceed(error);
                    return;
                }
                Utils.makeDownload(response, this._disposalListService.api);
                this._ref.close(true);
            });
    }
}
