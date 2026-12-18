import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { AppCalendarComponent, AppInputTextComponent, AppSelectComponent, BaseComponent, SharedImports, Utils } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { ISaveHoliday, IViewHoliday } from '@/models/holiday.model';
import { HolidayService } from '@/services/holiday.service';
import { HOLIDAY_KIND, HOLIDAY_KINDS, HOLIDAY_LIMIT } from '@/shared/constants/category.constants';

const API_DATE_FORMAT = 'YYYY-MM-DD';

// Đến ngày không trước Từ ngày; BE kiểm thêm cùng năm của lịch và Làm bù phải là Thứ Bảy / Chủ nhật
function dateRangeValidator(group: AbstractControl): ValidationErrors | null {
    const { fromDate, toDate } = group.value as { fromDate: string | null; toDate: string | null };
    return fromDate && toDate && toDate < fromDate ? { dateRange: true } : null;
}

// Thêm / sửa một dòng của lịch nghỉ năm đang xem; sửa dòng Tự sinh thì BE chuyển nguồn thành Sửa tay
@Component({
    selector: 'app-holiday-form-dialog',
    imports: [SharedImports, AppCalendarComponent, AppInputTextComponent, AppSelectComponent],
    templateUrl: './holiday-form-dialog.component.html',
})
export class HolidayFormDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _holidayService = inject(HolidayService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly year: number = this._config.data.year;
    readonly holiday: IViewHoliday | undefined = this._config.data.holiday;
    readonly kinds = HOLIDAY_KINDS;
    readonly nameMaxLength = HOLIDAY_LIMIT.NAME;
    // Lịch mở sẵn ở tháng 1 của năm đang xem
    readonly defaultDate = new Date(this.year, 0, 1);

    submitting = false;

    override form = new FormGroup(
        {
            fromDate: new FormControl<string | null>(null, Validators.required),
            toDate: new FormControl<string | null>(null, Validators.required),
            name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
            kind: new FormControl<number>(HOLIDAY_KIND.HOLIDAY, { nonNullable: true, validators: [Validators.required] }),
        },
        { validators: dateRangeValidator },
    );

    override ngOnInit(): void {
        if (this.holiday) {
            this.form.patchValue({
                fromDate: Utils.formatDateCallApi(this.holiday.fromDate, API_DATE_FORMAT),
                toDate: Utils.formatDateCallApi(this.holiday.toDate, API_DATE_FORMAT),
                name: this.holiday.name,
                kind: this.holiday.kind,
            });
        }
        // Nghỉ một ngày là việc hay gặp: chọn Từ ngày khi Đến ngày còn trống thì điền luôn
        this.form.controls.fromDate.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((fromDate) => {
            if (fromDate && !this.form.controls.toDate.value) this.form.controls.toDate.setValue(fromDate);
        });
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;
        if (this.form.hasError('dateRange')) {
            this.messageWarning('Đến ngày không được trước Từ ngày');
            return;
        }

        const value = this.form.getRawValue();
        const body: ISaveHoliday = { fromDate: value.fromDate!, toDate: value.toDate!, name: value.name.trim(), kind: value.kind };
        const request = this.holiday ? this._holidayService.update(this.holiday.id, body) : this._holidayService.create({ ...body, year: this.year });

        this.submitting = true;
        request
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, this.holiday ? 'Đã sửa ngày nghỉ' : 'Đã thêm ngày nghỉ')) this._ref.close(true);
            });
    }
}
