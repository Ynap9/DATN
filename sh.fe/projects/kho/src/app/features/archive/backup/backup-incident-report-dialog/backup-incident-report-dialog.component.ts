import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup } from '@angular/forms';
import { AppInputTextComponent, BaseComponent, SharedImports, Utils } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { IBackupIncident } from '@/models/backup.model';
import { BackupService } from '@/services/backup.service';
import { BACKUP_MAX_LENGTH } from '@/shared/constants/backup.constants';
import { readErrorResponse } from '@/shared/utils/file-response';

// Biên bản sự cố và phục hồi PL VII mẫu 04: hệ thống điền thời gian, nguyên nhân, lượt và tệp phục hồi; viên chức nhập kết quả kiểm lại (Đ31.5), kết quả xử lý
@Component({
    selector: 'app-backup-incident-report-dialog',
    imports: [SharedImports, AppInputTextComponent],
    template: `
        <div class="mb-4 text-sm text-muted-color">
            Phụ lục VII mẫu 04 · sự cố {{ incident.occurredDate | date: 'dd/MM/yyyy HH:mm' }}. Lưu trước khi tải để PDF in nội dung mới.
        </div>
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="flex flex-col gap-4">
                <app-input-text
                    label="Kết quả kiểm lại dữ liệu"
                    formControlName="checkResult"
                    [textarea]="true"
                    [rows]="3"
                    [maxlength]="'' + maxLength.TEXT"
                />
                <app-input-text
                    label="Kết quả xử lý"
                    formControlName="result"
                    [textarea]="true"
                    [rows]="3"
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
export class BackupIncidentReportDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _backupService = inject(BackupService);
    private readonly _destroyRef = inject(DestroyRef);
    private _saved = false;

    readonly incident: IBackupIncident = this._config.data.incident;
    readonly canUpdate: boolean = this._config.data.canUpdate;
    readonly maxLength = BACKUP_MAX_LENGTH;
    saving = false;
    downloading = false;

    override form = new FormGroup({
        checkResult: new FormControl(this.incident.checkResult ?? '', { nonNullable: true }),
        result: new FormControl(this.incident.result ?? '', { nonNullable: true }),
    });

    override ngOnInit(): void {
        if (!this.canUpdate) this.form.disable();
    }

    close() {
        this._ref.close(this._saved);
    }

    onSubmit() {
        const { occurredDate, causeType, description, isolation, scope, device } = this.incident;
        const value = this.form.getRawValue();
        this.saving = true;
        this._backupService
            .updateIncident(this.incident.id, {
                occurredDate,
                causeType,
                description,
                isolation,
                scope,
                device,
                checkResult: value.checkResult?.trim() || null,
                result: value.result?.trim() || null,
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
            .exportIncidentReport(this.incident.id)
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
