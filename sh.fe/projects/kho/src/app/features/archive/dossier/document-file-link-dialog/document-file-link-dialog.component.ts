import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { BaseComponent, SharedImports, StatusBadge } from '@app/ui';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { RadioButtonModule } from 'primeng/radiobutton';
import { TextareaModule } from 'primeng/textarea';
import { finalize } from 'rxjs';
import { ISharedFile, ISharedFileItem } from '@/models/document-file-link.model';
import { DocumentFileLinkService } from '@/services/document-file-link.service';
import { ARCHIVE_DECISION_NOTE_MAX_LENGTH, shortSha } from '@/shared/constants/archive.constants';

export interface IDocumentFileLinkDialogData {
    documentId: number;
    // Có quyền sửa và hồ sơ Đang lưu; không thì hộp chỉ xem
    canEdit: boolean;
}

// Hộp Tệp thuộc nhiều hồ sơ: các văn bản cùng tệp ở hồ sơ Đang lưu cùng phông, chọn một làm hồ sơ gốc kèm lý do.
// Nơi mở tải lại dấu mỗi khi đóng (người khác có thể vừa đổi hồ sơ gốc)
@Component({
    selector: 'app-document-file-link-dialog',
    imports: [SharedImports, StatusBadge, RadioButtonModule, TextareaModule],
    templateUrl: './document-file-link-dialog.component.html',
})
export class DocumentFileLinkDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _documentFileLinkService = inject(DocumentFileLinkService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly data: IDocumentFileLinkDialogData = this._config.data;
    readonly reasonMaxLength = ARCHIVE_DECISION_NOTE_MAX_LENGTH;
    readonly reason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(ARCHIVE_DECISION_NOTE_MAX_LENGTH)] });
    readonly shortSha = shortSha;

    file: ISharedFile | null = null;
    selectedId: number | null = null;
    saving = false;

    override ngOnInit(): void {
        this.load();
    }

    // Đặt lỗi (người khác vừa đổi hồ sơ gốc, hồ sơ đổi trạng thái) thì tải lại để thấy bản mới
    load() {
        this.loading = true;
        this._documentFileLinkService
            .findShared(this.data.documentId)
            .pipe(
                finalize(() => (this.loading = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res)) {
                    this._ref.close(false);
                    return;
                }
                this.file = res.data;
                this.selectedId = res.data.items.find((item) => item.isOriginal)?.documentId ?? null;
            });
    }

    // Chọn đúng hồ sơ đang là gốc thì không có gì để đặt
    get selectedIsOriginal() {
        return !!this.file?.items.find((item) => item.documentId === this.selectedId)?.isOriginal;
    }

    get canSet() {
        return !this.saving && this.selectedId !== null && !this.selectedIsOriginal && this.reason.valid && this.reason.value.trim().length > 0;
    }

    select(item: ISharedFileItem) {
        if (this.data.canEdit) this.selectedId = item.documentId;
    }

    cancel() {
        this._ref.close(false);
    }

    setOriginal() {
        if (!this.canSet) return;
        this.saving = true;
        this._documentFileLinkService
            .setOriginal(this.data.documentId, { originalDocumentId: this.selectedId!, reason: this.reason.value.trim() })
            .pipe(
                finalize(() => (this.saving = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (!this.isResponseSucceed(res, true, 'Đã đặt hồ sơ gốc')) {
                    this.load();
                    return;
                }
                this._ref.close(true);
            });
    }
}
