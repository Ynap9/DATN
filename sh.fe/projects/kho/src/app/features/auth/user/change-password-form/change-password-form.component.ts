import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { AuthService } from '@/core/auth/service/auth.service';
import { UserService } from '@/services/user.service';

// Đổi mật khẩu xong máy chủ thu hồi mọi phiên của tài khoản, nên về màn đăng nhập
@Component({
    selector: 'app-change-password-form',
    imports: [SharedImports, AppInputTextComponent],
    templateUrl: './change-password-form.component.html',
})
export class ChangePasswordFormComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _userService = inject(UserService);
    private readonly _authService = inject(AuthService);
    private readonly _destroyRef = inject(DestroyRef);

    submitting = false;

    override form = new FormGroup({
        currentPassword: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        newPassword: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        newPasswordConfirm: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    });

    get isMismatch() {
        const { newPassword, newPasswordConfirm } = this.form.controls;
        return newPasswordConfirm.dirty && !!newPasswordConfirm.value && newPassword.value !== newPasswordConfirm.value;
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid() || this.isMismatch) return;

        this.submitting = true;
        this._userService
            .changePassword(this.form.getRawValue())
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã đổi mật khẩu, hãy đăng nhập lại')) {
                    this._ref.close(true);
                    this._authService.logout();
                }
            });
    }
}
