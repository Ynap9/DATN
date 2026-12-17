import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { CheckboxModule } from 'primeng/checkbox';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { AgencyService } from '@/services/agency.service';
import { AUTH_ERROR_SEND_ACCOUNT_MAIL_FAILED } from '@/shared/constants/auth.constants';

// Cấp tài khoản vai trò Cơ quan nộp cho một cơ quan; vai trò cố định nên chỉ hiện để đọc
@Component({
    selector: 'app-agency-account-form',
    imports: [SharedImports, CheckboxModule, AppInputTextComponent],
    templateUrl: './agency-account-form.component.html',
})
export class AgencyAccountFormComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _agencyService = inject(AgencyService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly agencyId: number = this._config.data.agencyId;

    submitting = false;

    override form = new FormGroup({
        userName: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        fullName: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
        phoneNumber: new FormControl('', { nonNullable: true }),
        isRandomPassword: new FormControl(true, { nonNullable: true }),
        password: new FormControl({ value: '', disabled: true }, { nonNullable: true, validators: [Validators.required] }),
        passwordConfirm: new FormControl({ value: '', disabled: true }, { nonNullable: true, validators: [Validators.required] }),
    });

    override ngOnInit(): void {
        this.form.controls.isRandomPassword.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((isRandom) => {
            const { password, passwordConfirm } = this.form.controls;
            if (isRandom) {
                password.disable();
                passwordConfirm.disable();
            } else {
                password.enable();
                passwordConfirm.enable();
            }
        });
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;

        this.submitting = true;
        this._agencyService
            .createAccount(this.agencyId, this.form.getRawValue())
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                // Gửi mail lỗi thì tài khoản vẫn đã tạo và gắn vào cơ quan: báo cảnh báo rồi đóng để bảng tải lại
                if (res.code === AUTH_ERROR_SEND_ACCOUNT_MAIL_FAILED) {
                    this.messageWarning('Đã tạo tài khoản nhưng gửi mail lỗi');
                    this._ref.close(true);
                    return;
                }
                if (this.isResponseSucceed(res, true, 'Đã cấp tài khoản cơ quan nộp')) {
                    this._ref.close(true);
                }
            });
    }
}
