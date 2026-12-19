import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppCalendarComponent, AppInputNumberComponent, AppInputTextComponent, AppSelectComponent, BaseComponent, SharedImports, Utils } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { StorageMediumService } from '@/services/storage-medium.service';
import {
    STORAGE_MEDIUM_DURABILITY_YEARS_MAX,
    STORAGE_MEDIUM_MAX_LENGTH,
    STORAGE_MEDIUM_PURPOSES,
    STORAGE_MEDIUM_TYPES,
} from '@/shared/constants/storage-medium.constants';

const API_DATE_FORMAT = 'YYYY-MM-DD';

// Thêm / sửa phương tiện; độ bền nhập số năm hoặc ngày hết độ bền của nhà sản xuất, có ngày thì ngày thắng. Đóng trả Id đã lưu
@Component({
    selector: 'app-storage-medium-form',
    imports: [SharedImports, AppInputTextComponent, AppInputNumberComponent, AppSelectComponent, AppCalendarComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <app-input-text label="Mã" formControlName="code" [maxlength]="'' + maxLength.CODE" [required]="true" />
                <app-input-text label="Tên" formControlName="name" [maxlength]="'' + maxLength.NAME" [required]="true" />
                <app-select label="Loại" formControlName="type" [options]="types" optionLabel="label" optionValue="value" [required]="true" />
                <app-select label="Mục đích" formControlName="purpose" [options]="purposes" optionLabel="label" optionValue="value" [required]="true" />
                <app-input-text label="Số hiệu nhà sản xuất" formControlName="serialNumber" [maxlength]="'' + maxLength.SERIAL_NUMBER" />
                <app-input-number class="[&_input]:w-full" label="Dung lượng (GB)" formControlName="capacityGb" [isInteger]="false" [maxFractionDigits]="2" />
                <app-input-text class="sm:col-span-2" label="Nơi đặt" formControlName="location" [maxlength]="'' + maxLength.LOCATION" />
                <app-calendar label="Ngày đưa vào sử dụng" formControlName="inUseDate" valueFormat="YYYY-MM-DD" [required]="true" />
                <div></div>
                <app-input-number class="[&_input]:w-full" label="Độ bền (năm)" formControlName="durabilityYears" [useGrouping]="false" [min]="1"
                    [max]="durabilityYearsMax" />
                <app-calendar label="Hoặc ngày hết độ bền" formControlName="durabilityEndDate" valueFormat="YYYY-MM-DD" />
                <app-input-text class="sm:col-span-2" label="Ghi chú" formControlName="note" [maxlength]="'' + maxLength.NOTE" [textarea]="true" [rows]="2" />
            </div>
            <p class="mb-0 mt-3 text-sm text-muted-color">Hạn chuyển đổi = ngày hết độ bền − 1 năm; nhập cả hai thì dùng ngày hết độ bền.</p>
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" icon="pi pi-save" label="Lưu" [loading]="submitting" [disabled]="loading" />
            </div>
        </form>
    `,
})
export class StorageMediumFormComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _storageMediumService = inject(StorageMediumService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly id: number | undefined = this._config.data?.id;
    readonly maxLength = STORAGE_MEDIUM_MAX_LENGTH;
    readonly durabilityYearsMax = STORAGE_MEDIUM_DURABILITY_YEARS_MAX;
    readonly types = STORAGE_MEDIUM_TYPES;
    readonly purposes = STORAGE_MEDIUM_PURPOSES;

    submitting = false;

    override form = new FormGroup({
        code: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        type: new FormControl<number | null>(null, { validators: [Validators.required] }),
        purpose: new FormControl<number | null>(null, { validators: [Validators.required] }),
        serialNumber: new FormControl('', { nonNullable: true }),
        capacityGb: new FormControl<number | null>(null),
        location: new FormControl('', { nonNullable: true }),
        inUseDate: new FormControl<string | null>(null, { validators: [Validators.required] }),
        durabilityYears: new FormControl<number | null>(null),
        durabilityEndDate: new FormControl<string | null>(null),
        note: new FormControl('', { nonNullable: true }),
    });

    override ngOnInit(): void {
        if (!this.id) return;
        this.loading = true;
        this._storageMediumService
            .findById(this.id)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                const medium = res.data;
                this.form.patchValue({
                    code: medium.code,
                    name: medium.name,
                    type: medium.type,
                    purpose: medium.purpose,
                    serialNumber: medium.serialNumber ?? '',
                    capacityGb: medium.capacityGb ?? null,
                    location: medium.location ?? '',
                    inUseDate: Utils.formatDateCallApi(medium.inUseDate, API_DATE_FORMAT),
                    durabilityYears: medium.durabilityYears ?? null,
                    durabilityEndDate: medium.durabilityEndDate ? Utils.formatDateCallApi(medium.durabilityEndDate, API_DATE_FORMAT) : null,
                    note: medium.note ?? '',
                });
            });
    }

    close() {
        this._ref.close();
    }

    onSubmit() {
        if (this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        if (!value.durabilityYears && !value.durabilityEndDate) {
            this.messageWarning('Nhập độ bền (năm) hoặc ngày hết độ bền');
            return;
        }
        const body = {
            code: value.code.trim(),
            name: value.name.trim(),
            type: value.type!,
            purpose: value.purpose!,
            serialNumber: value.serialNumber.trim() || null,
            capacityGb: value.capacityGb,
            location: value.location.trim() || null,
            inUseDate: value.inUseDate!,
            durabilityYears: value.durabilityYears || null,
            durabilityEndDate: value.durabilityEndDate || null,
            note: value.note.trim() || null,
        };
        this.submitting = true;
        if (this.id) {
            const id = this.id;
            this._storageMediumService
                .update(id, body)
                .pipe(
                    finalize(() => (this.submitting = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => this.isResponseSucceed(res, true, 'Đã cập nhật phương tiện') && this._ref.close(id));
        } else {
            this._storageMediumService
                .create(body)
                .pipe(
                    finalize(() => (this.submitting = false)),
                    takeUntilDestroyed(this._destroyRef),
                )
                .subscribe((res) => this.isResponseSucceed(res, true, 'Đã thêm phương tiện') && this._ref.close(res.data));
        }
    }
}
