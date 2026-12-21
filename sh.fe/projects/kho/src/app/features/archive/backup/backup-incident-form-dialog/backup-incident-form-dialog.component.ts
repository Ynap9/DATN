import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppCalendarComponent, AppInputTextComponent, AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize, map } from 'rxjs';
import { IBackupIncident, ISaveBackupIncident } from '@/models/backup.model';
import { BackupService } from '@/services/backup.service';
import { BACKUP_CAUSES, BACKUP_MAX_LENGTH } from '@/shared/constants/backup.constants';

// Ghi / sửa sự cố (TT05 Đ31.1–31.3). Kết quả kiểm và kết quả xử lý nhập ở biên bản nên gửi lại nguyên giá trị đang có. Đóng trả id sự cố
@Component({
    selector: 'app-backup-incident-form-dialog',
    imports: [SharedImports, AppInputTextComponent, AppSelectComponent, AppCalendarComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <app-calendar
                    label="Thời điểm xảy ra"
                    formControlName="occurredDate"
                    [showTime]="true"
                    valueFormat="YYYY-MM-DDTHH:mm:ss"
                    [maxDate]="now"
                    [required]="true"
                />
                <app-select
                    label="Nguyên nhân"
                    formControlName="causeType"
                    [options]="causes"
                    optionLabel="label"
                    optionValue="value"
                    [required]="true"
                />
                <app-input-text
                    class="sm:col-span-2"
                    label="Mô tả"
                    formControlName="description"
                    [required]="true"
                    [textarea]="true"
                    [rows]="2"
                    [maxlength]="'' + maxLength.TEXT"
                />
                <app-input-text
                    class="sm:col-span-2"
                    label="Phạm vi ảnh hưởng"
                    formControlName="scope"
                    [maxlength]="'' + maxLength.TEXT"
                    placeholder="Ví dụ: Phông P_KHCN, 12 hồ sơ"
                />
                <app-input-text
                    class="sm:col-span-2"
                    label="Biện pháp cách ly"
                    formControlName="isolation"
                    [textarea]="true"
                    [rows]="2"
                    [maxlength]="'' + maxLength.TEXT"
                />
                <app-input-text
                    class="sm:col-span-2"
                    label="Thiết bị / địa chỉ thiết bị"
                    formControlName="device"
                    [maxlength]="'' + maxLength.SHORT_TEXT"
                />
            </div>
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" label="Lưu" [loading]="submitting" />
            </div>
        </form>
    `,
})
export class BackupIncidentFormDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _backupService = inject(BackupService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly incident: IBackupIncident | undefined = inject(DynamicDialogConfig).data?.incident;
    readonly causes = BACKUP_CAUSES;
    readonly maxLength = BACKUP_MAX_LENGTH;
    readonly now = new Date();
    submitting = false;

    override form = new FormGroup({
        occurredDate: new FormControl<string | null>(this.incident?.occurredDate ?? null, Validators.required),
        causeType: new FormControl<number | null>(this.incident?.causeType ?? null, Validators.required),
        description: new FormControl(this.incident?.description ?? '', { nonNullable: true, validators: [Validators.required] }),
        scope: new FormControl(this.incident?.scope ?? '', { nonNullable: true }),
        isolation: new FormControl(this.incident?.isolation ?? '', { nonNullable: true }),
        device: new FormControl(this.incident?.device ?? '', { nonNullable: true }),
    });

    close() {
        this._ref.close();
    }

    onSubmit() {
        this.form.controls.description.setValue(this.form.controls.description.value?.trim() ?? '');
        if (this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        const body: ISaveBackupIncident = {
            occurredDate: value.occurredDate!,
            causeType: value.causeType!,
            description: value.description,
            scope: value.scope?.trim() || null,
            isolation: value.isolation?.trim() || null,
            device: value.device?.trim() || null,
            checkResult: this.incident?.checkResult ?? null,
            result: this.incident?.result ?? null,
        };
        const incident = this.incident;
        const request$ = incident
            ? this._backupService.updateIncident(incident.id, body).pipe(map((res) => ({ ...res, data: incident.id })))
            : this._backupService.createIncident(body);
        this.submitting = true;
        request$
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã lưu sự cố')) this._ref.close(res.data);
            });
    }
}
