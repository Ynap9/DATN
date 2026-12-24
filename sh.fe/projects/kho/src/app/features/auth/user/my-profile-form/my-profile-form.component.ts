import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { SharedService } from '@/services/shared.service';
import { UserService } from '@/services/user.service';

// Người dùng sửa họ tên, email của chính mình; tên đăng nhập chỉ xem
@Component({
    selector: 'app-my-profile-form',
    imports: [SharedImports, AppInputTextComponent],
    templateUrl: './my-profile-form.component.html',
})
export class MyProfileFormComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _userService = inject(UserService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    submitting = false;

    override form = new FormGroup({
        userName: new FormControl({ value: this._sharedService.currentUser?.userName ?? '', disabled: true }, { nonNullable: true }),
        fullName: new FormControl(this._sharedService.currentUser?.fullName ?? '', { nonNullable: true, validators: [Validators.required] }),
        email: new FormControl(this._sharedService.currentUser?.email ?? '', { nonNullable: true, validators: [Validators.required, Validators.email] }),
    });

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;

        this.submitting = true;
        const { fullName, email } = this.form.getRawValue();
        const profile = { fullName: fullName.trim(), email: email.trim() };
        this._userService
            .updateMyProfile(profile)
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã cập nhật thông tin cá nhân')) {
                    const user = this._sharedService.currentUser;
                    if (user) Object.assign(user, profile);
                    this._ref.close(true);
                }
            });
    }
}
