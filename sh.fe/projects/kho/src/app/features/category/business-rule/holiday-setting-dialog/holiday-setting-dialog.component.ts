import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { AppInputTextComponent, AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { finalize } from 'rxjs';
import { IHolidaySetting } from '@/models/holiday.model';
import { HolidayService } from '@/services/holiday.service';
import { RoleService } from '@/services/role.service';
import { HOLIDAY_RUN_DATE_PATTERN } from '@/shared/constants/category.constants';

// Ô nhập chung chỉ hiện câu ở lỗi errorMessage nên lỗi mẫu ngày phải mang câu theo
function runDateValidator(control: AbstractControl<string>): ValidationErrors | null {
    return !control.value || HOLIDAY_RUN_DATE_PATTERN.test(control.value.trim()) ? null : { errorMessage: 'Nhập dạng dd/MM, ví dụ 01/10' };
}

// Cài đặt job sinh lịch nghỉ năm sau: ngày chạy hằng năm, bật nghỉ bù, vai trò nhận thông báo khi sinh xong
@Component({
    selector: 'app-holiday-setting-dialog',
    imports: [SharedImports, AppInputTextComponent, AppSelectComponent, ToggleSwitchModule],
    templateUrl: './holiday-setting-dialog.component.html',
})
export class HolidaySettingDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _holidayService = inject(HolidayService);
    private readonly _roleService = inject(RoleService);
    private readonly _destroyRef = inject(DestroyRef);

    private readonly _setting: IHolidaySetting | null = this._config.data.setting;

    roleOptions: { label: string; value: string }[] = [];
    submitting = false;

    override form = new FormGroup({
        runDate: new FormControl('', { nonNullable: true, validators: [Validators.required, runDateValidator] }),
        compensatoryEnabled: new FormControl(true, { nonNullable: true }),
        notifyRoleName: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    });

    override ngOnInit(): void {
        if (this._setting) this.form.patchValue(this._setting);
        this.loading = true;
        this._roleService
            .dropdown()
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res)) this.roleOptions = res.data.map((role) => ({ label: role.name, value: role.name }));
            });
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;

        const value = this.form.getRawValue();
        this.submitting = true;
        this._holidayService
            .updateSettings({ ...value, runDate: value.runDate.trim() })
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lưu cài đặt sinh lịch tự động')) this._ref.close(true);
            });
    }
}
