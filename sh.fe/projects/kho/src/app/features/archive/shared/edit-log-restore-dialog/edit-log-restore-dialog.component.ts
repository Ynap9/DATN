import { formatDate } from '@angular/common';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { TextareaModule } from 'primeng/textarea';
import { IArchiveEditLog, IArchiveRestorePreviewItem } from '@/models/archive-edit.model';
import { ArchiveEditLogService } from '@/services/archive-edit-log.service';
import { ARCHIVE_DECISION_NOTE_MAX_LENGTH } from '@/shared/constants/archive.constants';

// Hộp Khôi phục (hồ sơ và văn bản): bảng Trường | Hiện tại | Sau khôi phục, lý do bắt buộc; đóng trả true khi đã khôi phục
@Component({
    selector: 'app-edit-log-restore-dialog',
    imports: [SharedImports, TextareaModule],
    templateUrl: './edit-log-restore-dialog.component.html',
})
export class EditLogRestoreDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _archiveEditLogService = inject(ArchiveEditLogService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly log: IArchiveEditLog = this._config.data.log;
    readonly reasonMaxLength = ARCHIVE_DECISION_NOTE_MAX_LENGTH;
    readonly reason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(ARCHIVE_DECISION_NOTE_MAX_LENGTH)] });
    readonly subtitle = `Về giá trị trước lần sửa ${this.log.createdDate ? formatDate(this.log.createdDate, 'dd/MM/yyyy HH:mm', 'en-US') : ''}${this.log.createdByName ? ' của ' + this.log.createdByName : ''}`;

    items: IArchiveRestorePreviewItem[] = [];
    restoring = false;

    override ngOnInit(): void {
        this.loading = true;
        this._archiveEditLogService
            .previewRestore(this.log.id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.loading = false;
                    if (this.isResponseSucceed(res)) this.items = res.data;
                },
                error: () => (this.loading = false),
            });
    }

    get hasMode() {
        return this.items.some((item) => item.field === 'mode');
    }

    get canRestore() {
        return !this.restoring && !this.loading && this.reason.valid && this.reason.value.trim().length > 0;
    }

    cancel() {
        this._ref.close(false);
    }

    restore() {
        if (!this.canRestore) return;
        this.restoring = true;
        this._archiveEditLogService
            .restore(this.log.id, this.reason.value.trim())
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.restoring = false;
                    if (this.isResponseSucceed(res, true, 'Đã khôi phục')) this._ref.close(true);
                },
                error: () => (this.restoring = false),
            });
    }
}
