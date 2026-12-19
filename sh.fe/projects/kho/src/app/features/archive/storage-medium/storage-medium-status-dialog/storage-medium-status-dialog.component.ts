import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppCalendarComponent, AppSelectComponent, BaseComponent, SharedImports, Utils } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IStorageMedium, IStorageMediumOption } from '@/models/storage-medium.model';
import { StorageMediumService } from '@/services/storage-medium.service';
import { STORAGE_MEDIUM_STATUS } from '@/shared/constants/storage-medium.constants';

const API_DATE_FORMAT = 'YYYY-MM-DD';

// Đổi trạng thái phương tiện Đang dùng; cả hai trạng thái đích là cuối, không quay lại.
// Đã chuyển đổi bắt buộc phương tiện thay thế (khác, đang dùng) và ngày chuyển đổi. Đóng trả true khi đã lưu
@Component({
    selector: 'app-storage-medium-status-dialog',
    imports: [SharedImports, AppSelectComponent, AppCalendarComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="flex flex-col gap-4">
                <app-select label="Trạng thái mới" formControlName="status" [options]="statuses" optionLabel="label" optionValue="value" [required]="true"
                    (onChange)="syncFields()" />
                @if (isConverted) {
                    <app-select label="Phương tiện thay thế" formControlName="replacedById" [options]="options" optionLabel="label" optionValue="id"
                        [filter]="true" [required]="true" />
                    <app-calendar label="Ngày chuyển đổi" formControlName="convertedDate" valueFormat="YYYY-MM-DD" [required]="true" />
                }
            </div>
            <p class="mb-0 mt-3 text-sm text-muted-color">Sau khi đổi, phương tiện không quay lại Đang dùng.</p>
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" icon="pi pi-save" label="Lưu" [loading]="saving" />
            </div>
        </form>
    `,
})
export class StorageMediumStatusDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _storageMediumService = inject(StorageMediumService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly medium: IStorageMedium = this._config.data.medium;
    readonly statuses = [
        { value: STORAGE_MEDIUM_STATUS.CONVERTED, label: 'Đã chuyển đổi' },
        { value: STORAGE_MEDIUM_STATUS.RETIRED, label: 'Ngừng dùng' },
    ];

    options: (IStorageMediumOption & { label: string })[] = [];
    saving = false;

    override form = new FormGroup({
        status: new FormControl<number>(STORAGE_MEDIUM_STATUS.CONVERTED, { nonNullable: true }),
        replacedById: new FormControl<number | null>(null),
        convertedDate: new FormControl<string | null>(Utils.formatDateCallApi(new Date(), API_DATE_FORMAT)),
    });

    get isConverted() {
        return this.form.controls.status.value === STORAGE_MEDIUM_STATUS.CONVERTED;
    }

    override ngOnInit(): void {
        this.syncFields();
        this._storageMediumService
            .findInUseOptions()
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) return;
                this.options = res.data.filter((item) => item.id !== this.medium.id).map((item) => ({ ...item, label: `${item.code} · ${item.name}` }));
            });
    }

    // Chỉ Đã chuyển đổi mới cần thay thế + ngày nên chỉ lúc đó mới bắt buộc
    syncFields() {
        const { replacedById, convertedDate } = this.form.controls;
        for (const control of [replacedById, convertedDate]) {
            control.setValidators(this.isConverted ? [Validators.required] : []);
            control.updateValueAndValidity();
        }
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        this.saving = true;
        this._storageMediumService
            .changeStatus(this.medium.id, {
                status: value.status,
                replacedById: this.isConverted ? value.replacedById : null,
                convertedDate: this.isConverted ? value.convertedDate : null,
            })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã đổi trạng thái phương tiện')) this._ref.close(true);
            });
    }
}
