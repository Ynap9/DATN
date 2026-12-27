import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { BaseComponent, SharedImports } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { TextareaModule } from 'primeng/textarea';
import { IArchiveDossierDetail, IArchiveDossierField } from '@/models/archive-dossier.model';
import { IUpdateArchiveDossier } from '@/models/archive-edit.model';
import { ArchiveDossierService } from '@/services/archive-dossier.service';
import {
    ARCHIVE_DECISION_NOTE_MAX_LENGTH,
    ARCHIVE_DOSSIER_EDIT_FIELDS,
    ARCHIVE_DOSSIER_REQUIRED_FIELDS,
    ARCHIVE_EDIT_ERROR,
    ARCHIVE_MAINTENANCE_YEARS,
} from '@/shared/constants/archive.constants';
import { maxPublishLevel, publishLevelBadge } from '@/shared/constants/usage.constants';
import { ArchiveFieldInputComponent, archiveRequiredValidator, toArchiveControlValue, toArchiveRawValue } from '../../shared/archive-field-input.component';

const PERMANENT_MAINTENANCE = '01';
// Ô chiếm cả hai cột
const WIDE_FIELDS = ['title', 'description'];

// Hộp Sửa đặc tả hồ sơ: các ô sửa được theo loại hồ sơ, năm hết hạn tự tính lại ngay khi đổi thời gian kết thúc / thời hạn, lý do bắt buộc.
// Thời hạn ngắn hơn văn bản dài nhất (2143) hiện khối đỏ trong hộp, không đóng hộp
@Component({
    selector: 'app-dossier-edit-dialog',
    imports: [SharedImports, TextareaModule, ArchiveFieldInputComponent],
    templateUrl: './dossier-edit-dialog.component.html',
})
export class DossierEditDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _archiveDossierService = inject(ArchiveDossierService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly dossier: IArchiveDossierDetail = this._config.data.dossier;
    readonly reasonMaxLength = ARCHIVE_DECISION_NOTE_MAX_LENGTH;
    readonly fields: IArchiveDossierField[] = ARCHIVE_DOSSIER_EDIT_FIELDS.map((code) => this.dossier.fields.find((field) => field.code === code)).filter(
        (field): field is IArchiveDossierField => !!field,
    );
    readonly fieldsForm = new FormGroup<Record<string, FormControl>>(
        Object.fromEntries(
            this.fields.map((field) => [
                field.code,
                new FormControl(toArchiveControlValue(field, field.value), ARCHIVE_DOSSIER_REQUIRED_FIELDS.includes(field.code) ? archiveRequiredValidator : []),
            ]),
        ),
    );
    readonly reason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(ARCHIVE_DECISION_NOTE_MAX_LENGTH)] });

    saving = false;
    blockError: string | null = null;

    // Gói tài liệu không có thời hạn nên không có năm hết hạn
    readonly hasMaintenance = this.fields.some((field) => field.code === 'maintenance');

    isRequired(field: IArchiveDossierField) {
        return ARCHIVE_DOSSIER_REQUIRED_FIELDS.includes(field.code);
    }

    isWide(field: IArchiveDossierField) {
        return WIDE_FIELDS.includes(field.code);
    }

    // Năm hết hạn = năm kết thúc + số năm của thời hạn (cùng bảng với BE); vĩnh viễn / khác không có năm
    get expiryText() {
        const maintenance = this.fieldsForm.controls['maintenance']?.value as string | null;
        const endDate = this.fieldsForm.controls['endDate']?.value as Date | null;
        if (maintenance === PERMANENT_MAINTENANCE) return 'Không (vĩnh viễn)';
        const years = maintenance ? ARCHIVE_MAINTENANCE_YEARS[maintenance] : undefined;
        if (!years) return 'Không';
        return endDate ? String(endDate.getFullYear() + years) : 'Chưa có thời gian kết thúc';
    }

    // Chế độ sử dụng đang chọn không cho giữ mức công bố hiện tại thì báo trước khi lưu
    get publishWarning() {
        const maxLevel = maxPublishLevel(this.fieldsForm.controls['mode']?.value as string | null);
        if (this.dossier.publishLevel <= maxLevel) return null;
        return `Lưu xong, mức công bố tự hạ từ ${publishLevelBadge(this.dossier.publishLevel).label} xuống ${publishLevelBadge(maxLevel).label}. Muốn công bố lại phải gửi đề xuất.`;
    }

    get canSave() {
        return !this.saving && this.fieldsForm.valid && this.reason.valid && this.reason.value.trim().length > 0;
    }

    cancel() {
        this._ref.close(false);
    }

    save() {
        if (!this.canSave) return;
        const value = (code: string) => {
            const field = this.fields.find((item) => item.code === code);
            return field ? toArchiveRawValue(field, this.fieldsForm.controls[code].value) : '';
        };
        const body = {
            ...Object.fromEntries(ARCHIVE_DOSSIER_EDIT_FIELDS.map((code) => [code, value(code)])),
            reason: this.reason.value.trim(),
        } as IUpdateArchiveDossier;
        this.saving = true;
        this.blockError = null;
        this._archiveDossierService
            .update(this.dossier.id, body)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.saving = false;
                    if (this.isResponseSucceed(res, false, 'Đã lưu đặc tả hồ sơ')) {
                        this._ref.close(true);
                    } else if (res.code === ARCHIVE_EDIT_ERROR.DOSSIER_MAINTENANCE_TOO_SHORT) {
                        this.blockError = res.message;
                    } else if (res.code === ARCHIVE_EDIT_ERROR.NO_CHANGE) {
                        this.messageWarning(res.message);
                    } else {
                        this.messageError(res.message);
                    }
                },
                error: () => (this.saving = false),
            });
    }
}
