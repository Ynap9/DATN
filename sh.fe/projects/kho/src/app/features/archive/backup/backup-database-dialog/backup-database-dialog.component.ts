import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppCalendarComponent, AppInputTextComponent, BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IBackupIncident } from '@/models/backup.model';
import { BackupService } from '@/services/backup.service';
import { BACKUP_MAX_LENGTH } from '@/shared/constants/backup.constants';

// Ghi lại việc phục hồi CSDL đã làm bằng SQL Server ngoài hệ thống; người phục hồi là tài khoản đang ghi. Đóng trả true khi đã lưu
@Component({
    selector: 'app-backup-database-dialog',
    imports: [SharedImports, AppCalendarComponent, AppInputTextComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="flex flex-col gap-4">
                <app-calendar
                    label="Thời điểm phục hồi"
                    formControlName="restoredDate"
                    [showTime]="true"
                    valueFormat="YYYY-MM-DDTHH:mm:ss"
                    [maxDate]="now"
                    [required]="true"
                />
                <app-input-text
                    label="Kết quả"
                    formControlName="result"
                    [required]="true"
                    [textarea]="true"
                    [rows]="3"
                    [maxlength]="'' + maxLength.TEXT"
                />
            </div>
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Hủy" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" label="Lưu" [loading]="submitting" />
            </div>
        </form>
    `,
})
export class BackupDatabaseDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _backupService = inject(BackupService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly incident: IBackupIncident = inject(DynamicDialogConfig).data.incident;
    readonly maxLength = BACKUP_MAX_LENGTH;
    readonly now = new Date();
    submitting = false;

    override form = new FormGroup({
        restoredDate: new FormControl<string | null>(this.incident.databaseRestoredDate ?? null, Validators.required),
        result: new FormControl(this.incident.databaseRestoreResult ?? '', { nonNullable: true, validators: [Validators.required] }),
    });

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        this.form.controls.result.setValue(this.form.controls.result.value?.trim() ?? '');
        if (this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        this.submitting = true;
        this._backupService
            .recordDatabaseRestore(this.incident.id, { restoredDate: value.restoredDate!, result: value.result })
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, 'Đã ghi kết quả phục hồi cơ sở dữ liệu')) this._ref.close(true);
            });
    }
}
