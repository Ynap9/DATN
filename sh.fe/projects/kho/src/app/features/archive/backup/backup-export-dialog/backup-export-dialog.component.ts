import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AppCalendarComponent, AppInputNumberComponent, AppSelectComponent, BaseComponent, SharedImports, Utils } from '@app/ui';
import moment from 'moment';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { BackupService } from '@/services/backup.service';
import { BACKUP_QUARTERS } from '@/shared/constants/backup.constants';
import { readErrorResponse } from '@/shared/utils/file-response';

export const BACKUP_EXPORT_MODE = { LOG: 'log', QUARTER: 'quarter', PROCESS: 'process' } as const;
export type BackupExportMode = (typeof BACKUP_EXPORT_MODE)[keyof typeof BACKUP_EXPORT_MODE];
export const BACKUP_EXPORT_HEADERS: Record<BackupExportMode, string> = {
    log: 'Nhật ký sao lưu',
    quarter: 'Báo cáo quý',
    process: 'Hồ sơ quá trình sao lưu',
};

const API_DATE_FORMAT = 'YYYY-MM-DD';

// Chọn khoảng ngày (nhật ký PL VII mẫu 02, ZIP hồ sơ quá trình Đ30.3h) hoặc quý (báo cáo Đ30.2) rồi tải
@Component({
    selector: 'app-backup-export-dialog',
    imports: [SharedImports, AppCalendarComponent, AppSelectComponent, AppInputNumberComponent],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
            <div class="grid grid-cols-1 gap-4 sm:grid-cols-2">
                @if (mode === modes.QUARTER) {
                    <app-select
                        label="Quý"
                        formControlName="quarter"
                        [options]="quarters"
                        optionLabel="label"
                        optionValue="value"
                        [required]="true"
                    />
                    <app-input-number
                        class="[&_input]:w-full"
                        label="Năm"
                        formControlName="year"
                        [useGrouping]="false"
                        [min]="2000"
                        [max]="9999"
                        [required]="true"
                    />
                } @else {
                    <app-calendar label="Từ ngày" formControlName="fromDate" valueFormat="YYYY-MM-DD" [required]="true" />
                    <app-calendar label="Đến ngày" formControlName="toDate" valueFormat="YYYY-MM-DD" [required]="true" />
                }
            </div>
            <div class="mt-3 text-sm text-muted-color">{{ note }}</div>
            <div class="mt-6 flex justify-end gap-2">
                <p-button label="Đóng" severity="secondary" [outlined]="true" (onClick)="close()" />
                <p-button type="submit" icon="pi pi-download" label="Tải về" [loading]="downloading" />
            </div>
        </form>
    `,
})
export class BackupExportDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _backupService = inject(BackupService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly modes = BACKUP_EXPORT_MODE;
    readonly mode: BackupExportMode = inject(DynamicDialogConfig).data.mode;
    readonly quarters = BACKUP_QUARTERS;
    readonly note = {
        log: 'PDF theo Phụ lục VII mẫu 02, mỗi lượt sao lưu một dòng.',
        quarter: 'Excel tổng hợp lượt sao lưu, lỗi và sự cố trong quý để gửi cơ quan quản lý ngoài hệ thống.',
        process: 'ZIP gồm nhật ký, biên bản các lượt sao lưu và biên bản sự cố trong khoảng ngày.',
    }[this.mode];
    downloading = false;

    override form = new FormGroup({
        fromDate: new FormControl<string | null>(moment().startOf('month').format(API_DATE_FORMAT), Validators.required),
        toDate: new FormControl<string | null>(moment().format(API_DATE_FORMAT), Validators.required),
        quarter: new FormControl(moment().quarter(), { nonNullable: true, validators: Validators.required }),
        year: new FormControl<number | null>(moment().year(), Validators.required),
    });

    close() {
        this._ref.close();
    }

    onSubmit() {
        if (this.isFormInvalid()) return;
        const value = this.form.getRawValue();
        const request$ =
            this.mode === BACKUP_EXPORT_MODE.QUARTER
                ? this._backupService.exportQuarterReport(value.year!, value.quarter)
                : this.mode === BACKUP_EXPORT_MODE.LOG
                  ? this._backupService.exportLog(value.fromDate!, value.toDate!)
                  : this._backupService.exportProcessZip(value.fromDate!, value.toDate!);
        this.downloading = true;
        request$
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
