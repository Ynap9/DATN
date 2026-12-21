import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputNumberComponent, AppInputTextComponent, AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { CheckboxModule } from 'primeng/checkbox';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { ISaveHolidayRule, IViewHolidayRule } from '@/models/holiday.model';
import { HolidayService } from '@/services/holiday.service';
import { HOLIDAY_CALENDAR_TYPE, HOLIDAY_CALENDAR_TYPES, HOLIDAY_LIMIT } from '@/shared/constants/category.constants';

// Thêm / sửa một quy tắc ngày lễ. Ngày, tháng theo loại lịch; Tết âm lịch bắt đầu 28 Chạp năm âm trước nên ghi 28/12.
// BE kiểm ngày có thật (dương lịch theo năm nhuận, âm lịch tới 30)
@Component({
    selector: 'app-holiday-rule-form-dialog',
    imports: [SharedImports, AppInputTextComponent, AppInputNumberComponent, AppSelectComponent, CheckboxModule],
    templateUrl: './holiday-rule-form-dialog.component.html',
})
export class HolidayRuleFormDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _holidayService = inject(HolidayService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly rule: IViewHolidayRule | undefined = this._config.data.rule;
    readonly calendarTypes = HOLIDAY_CALENDAR_TYPES;
    readonly limit = HOLIDAY_LIMIT;

    submitting = false;

    override form = new FormGroup({
        name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        calendarType: new FormControl<number>(HOLIDAY_CALENDAR_TYPE.SOLAR, { nonNullable: true, validators: [Validators.required] }),
        day: new FormControl<number | null>(null, [Validators.required, Validators.min(1), Validators.max(HOLIDAY_LIMIT.SOLAR_MAX_DAY)]),
        month: new FormControl<number | null>(null, [Validators.required, Validators.min(1), Validators.max(HOLIDAY_LIMIT.MONTHS)]),
        dayCount: new FormControl<number | null>(1, [Validators.required, Validators.min(1), Validators.max(HOLIDAY_LIMIT.MAX_DAY_COUNT)]),
        fromYear: new FormControl<number | null>(new Date().getFullYear(), [
            Validators.required,
            Validators.min(HOLIDAY_LIMIT.MIN_YEAR),
            Validators.max(HOLIDAY_LIMIT.MAX_YEAR),
        ]),
        note: new FormControl('', { nonNullable: true }),
        isActive: new FormControl(true, { nonNullable: true }),
    });

    get isLunar() {
        return this.form.controls.calendarType.value === HOLIDAY_CALENDAR_TYPE.LUNAR;
    }

    override ngOnInit(): void {
        if (this.rule) {
            this.form.patchValue({ ...this.rule, note: this.rule.note ?? '' });
        }
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;

        const value = this.form.getRawValue();
        const body: ISaveHolidayRule = {
            name: value.name.trim(),
            calendarType: value.calendarType,
            day: value.day!,
            month: value.month!,
            dayCount: value.dayCount!,
            fromYear: value.fromYear!,
            note: value.note?.trim() || null,
            isActive: value.isActive,
        };
        const request = this.rule ? this._holidayService.updateRule(this.rule.id, body) : this._holidayService.createRule(body);

        this.submitting = true;
        request
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, this.rule ? 'Đã sửa quy tắc ngày lễ' : 'Đã thêm quy tắc ngày lễ')) this._ref.close(true);
            });
    }
}
