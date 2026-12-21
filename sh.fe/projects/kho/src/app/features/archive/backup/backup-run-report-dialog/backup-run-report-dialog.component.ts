import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports, Utils } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IBackupRun } from '@/models/backup.model';
import { BackupService } from '@/services/backup.service';
import { BACKUP_MAX_LENGTH, BACKUP_RUN_STATUS, BACKUP_TRIGGER_JOB } from '@/shared/constants/backup.constants';
import { readErrorResponse } from '@/shared/utils/file-response';

// Biên bản sao lưu PL VII mẫu 03: số liệu lấy từ lượt, viên chức nhập địa điểm, đề xuất khắc phục (bắt buộc khi lượt không đạt, Đ30.3d) và kết quả.
// Người chỉ xem vẫn tải được PDF
@Component({
    selector: 'app-backup-run-report-dialog',
    imports: [SharedImports, AppInputTextComponent],
    template: `
        <div class="mb-4 text-sm text-muted-color">
            Phụ lục VII mẫu 03 · lượt {{ run.kindName.toLowerCase() }} {{ run.startedDate | date: 'dd/MM/yyyy' }}. Lưu trước khi tải để PDF
            in nội dung mới.
        </div>
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="flex flex-col gap-4">
                <app-input-text label="Địa điểm" formControlName="location" [required]="true" [maxlength]="'' + maxLength.SHORT_TEXT" />
                <app-input-text label="Người sao lưu" [formControl]="runner" />
                <app-input-text
                    label="Đề xuất khắc phục"
                    formControlName="proposedFix"
                    [required]="!passed"
                    [textarea]="true"
                    [rows]="2"
                    [maxlength]="'' + maxLength.TEXT"
                />
                <app-input-text
                    [label]="passed ? 'Kết quả' : 'Kết quả khắc phục'"
                    formControlName="result"
                    [textarea]="true"
                    [rows]="2"
                    [maxlength]="'' + maxLength.TEXT"
                />
            </div>
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Đóng" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button
                    icon="pi pi-download"
                    label="Tải PDF"
                    severity="secondary"
                    [outlined]="true"
                    [loading]="downloading"
                    [disabled]="form.dirty"
                    (onClick)="download()"
                />
                @if (canUpdate) {
                    <p-button type="submit" label="Lưu" [loading]="saving" />
                }
            </div>
        </form>
    `,
})
export class BackupRunReportDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _backupService = inject(BackupService);
    private readonly _destroyRef = inject(DestroyRef);
    private _saved = false;

    readonly run: IBackupRun = this._config.data.run;
    readonly canUpdate: boolean = this._config.data.canUpdate;
    readonly passed = this.run.status === BACKUP_RUN_STATUS.PASSED;
    readonly maxLength = BACKUP_MAX_LENGTH;
    readonly runner = new FormControl({
        value: this.run.trigger === BACKUP_TRIGGER_JOB ? 'Hệ thống (chạy theo lịch)' : this.run.createdByName,
        disabled: true,
    });
    saving = false;
    downloading = false;

    override form = new FormGroup({
        location: new FormControl(this.run.location ?? '', { nonNullable: true, validators: [Validators.required] }),
        proposedFix: new FormControl(this.run.proposedFix ?? '', {
            nonNullable: true,
            validators: this.passed ? [] : [Validators.required],
        }),
        result: new FormControl(this.run.result ?? '', { nonNullable: true }),
    });

    override ngOnInit(): void {
        if (!this.canUpdate) this.form.disable();
    }

    close() {
        this._ref.close(this._saved);
    }

    onSubmit() {
        // Ô chỉ có khoảng trắng tính là trống
        for (const control of Object.values(this.form.controls)) {
            const trimmed = control.value?.trim() ?? '';
            if (trimmed !== control.value) control.setValue(trimmed);
        }
        if (this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        this.saving = true;
        this._backupService
            .updateRunReport(this.run.id, {
                location: value.location,
                proposedFix: value.proposedFix || null,
                result: value.result || null,
            })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, true, 'Đã lưu biên bản')) return;
                this._saved = true;
                this.form.markAsPristine();
            });
    }

    download() {
        this.downloading = true;
        this._backupService
            .exportRunReport(this.run.id)
            .pipe(
                finalize(() => (this.downloading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe(async (response) => {
                const error = await readErrorResponse(response);
                if (error) this.isResponseSucceed(error);
                else Utils.makeDownload(response, this._backupService.api);
            });
    }
}
