import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppCalendarComponent, AppInputTextComponent, BaseComponent, SharedImports, Utils } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { FondsService } from '@/services/fonds.service';
import { FONDS_MAX_LENGTH } from '@/shared/constants/archive.constants';
import { refreshInvalidControls } from '../fonds-form.utils';

const API_DATE_FORMAT = 'YYYY-MM-DD';

// Đóng phông (TT05 Đ4.1a chỉ có Mở / Đóng): trạng thái cuối, không mở lại; bắt buộc ngày đóng và lý do
@Component({
    selector: 'app-fonds-close-dialog',
    imports: [SharedImports, AppCalendarComponent, AppInputTextComponent],
    templateUrl: './fonds-close-dialog.component.html',
})
export class FondsCloseDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _fondsService = inject(FondsService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly fondsId: number = this._config.data.fondsId;
    readonly fondsCode: string = this._config.data.fondsCode;
    readonly maxLength = FONDS_MAX_LENGTH;

    submitting = false;

    override form = new FormGroup({
        closedDate: new FormControl<string | null>(Utils.formatDateCallApi(new Date(), API_DATE_FORMAT), Validators.required),
        basis: new FormControl('', { nonNullable: true }),
        reason: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    });

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) {
            refreshInvalidControls(this.form);
            return;
        }
        const value = this.form.getRawValue();
        this.confirmDelete(
            { header: `Đóng phông ${this.fondsCode}?`, message: 'Đóng rồi không mở lại được. Phông sẽ không nhận thêm lần nộp.', acceptLabel: 'Đóng phông' },
            () => {
                this.submitting = true;
                this._fondsService
                    .close(this.fondsId, { closedDate: value.closedDate!, basis: value.basis.trim() || null, reason: value.reason.trim() })
                    .pipe(
                        finalize(() => (this.submitting = false)),
                        takeUntilDestroyed(this._destroyRef),
                    )
                    .subscribe((res) => {
                        if (this.isResponseSucceed(res, true, `Đã đóng phông ${this.fondsCode}`)) this._ref.close(true);
                    });
            },
        );
    }
}
