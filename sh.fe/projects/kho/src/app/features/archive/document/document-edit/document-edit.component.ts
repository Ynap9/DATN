import { DOCUMENT } from '@angular/common';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { BaseComponent, SharedImports } from '@app/ui';
import { TextareaModule } from 'primeng/textarea';
import { IArchiveDocumentEditField, IArchiveDocumentForEdit } from '@/models/archive-edit.model';
import { ArchiveDocumentService } from '@/services/archive-document.service';
import { SharedService } from '@/services/shared.service';
import { PdfViewerComponent } from '@/shared/components/pdf-viewer/pdf-viewer.component';
import {
    ARCHIVE_DECISION_NOTE_MAX_LENGTH,
    ARCHIVE_DOSSIER_STATUS,
    ARCHIVE_EDIT_ERROR,
    ARCHIVE_FIELD_SOURCE_INTERNAL,
    archiveDocumentEditUrl,
    dossierDocumentUrl,
} from '@/shared/constants/archive.constants';
import { PDF_PAGE_PARAM } from '@/shared/constants/full-text-search.constants';
import { SEARCH_BACK_STATE } from '@/shared/constants/usage.constants';
import { numberParam } from '@/shared/utils/number-param';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { ArchiveFieldInputComponent, archiveRequiredValidator, toArchiveControlValue, toArchiveRawValue } from '../../shared/archive-field-input.component';
import { DocumentEditLogDialogComponent } from './document-edit-log-dialog.component';
import { DocumentVersionDialogComponent } from './document-version-dialog.component';

// Sửa đặc tả văn bản theo khung màn nhập liệu: PDF trái, trường phải; chỉ trường "Cho sửa" của loại văn bản sửa được, lý do không bắt buộc.
// Ctrl + Enter lưu, Ctrl + ↑ / ↓ sang văn bản trước / sau trong hồ sơ (có thay đổi chưa lưu thì hỏi)
@Component({
    selector: 'app-document-edit',
    imports: [SharedImports, TextareaModule, PdfViewerComponent, ArchiveFieldInputComponent],
    templateUrl: './document-edit.component.html',
})
export class DocumentEditComponent extends BaseComponent {
    private readonly _archiveDocumentService = inject(ArchiveDocumentService);
    private readonly _sharedService = inject(SharedService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly canUpdate = this._sharedService.isGranted(PermissionConstants.FUNCTION_ARCHIVE_UPDATE);
    readonly reasonMaxLength = ARCHIVE_DECISION_NOTE_MAX_LENGTH;
    readonly internalSource = ARCHIVE_FIELD_SOURCE_INTERNAL;

    document: IArchiveDocumentForEdit | null = null;
    fieldsForm = new FormGroup<Record<string, FormControl>>({});
    reason = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(ARCHIVE_DECISION_NOTE_MAX_LENGTH)] });
    pdfUrl: string | null = null;
    startPage: number | null = null;
    saving = false;

    // Bắt phím ở pha capture: ô chọn / lịch của PrimeNG chặn lan Enter và ↑ / ↓ nên lắng nghe thường không nhận được
    constructor() {
        super();
        const document = inject(DOCUMENT);
        const listener = (event: KeyboardEvent) => this.onKeydown(event);
        document.addEventListener('keydown', listener, true);
        this._destroyRef.onDestroy(() => document.removeEventListener('keydown', listener, true));
    }

    override ngOnInit(): void {
        this._activatedRoute.paramMap.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((params) => this.load(Number(params.get('id'))));
    }

    // Có quyền sửa và hồ sơ Đang lưu
    get editable() {
        return this.canUpdate && this.document?.dossierStatus === ARCHIVE_DOSSIER_STATUS.ACTIVE;
    }

    get locationText() {
        if (!this.document) return '';
        return [this.document.fondsCode, ...this.document.groupPath.map((group) => group.name), this.document.dossierFileCode].join(' › ');
    }

    get editableCount() {
        return this.editable ? this.document!.editableCount : 0;
    }

    get lockedCount() {
        return this.document!.fields.length - this.editableCount;
    }

    isFieldEditable(field: IArchiveDocumentEditField) {
        return this.editable && field.allowEdit;
    }

    // Trường đã đổi: mã → giá trị thô (rỗng là xoá)
    changedValues() {
        const values: Record<string, string> = {};
        for (const field of this.document?.fields ?? []) {
            if (!this.isFieldEditable(field)) continue;
            const raw = toArchiveRawValue(field, this.fieldsForm.controls[field.code].value);
            if (raw !== (field.value ?? '')) values[field.code] = raw;
        }
        return values;
    }

    hasChanges() {
        return Object.keys(this.changedValues()).length > 0;
    }

    onKeydown(event: KeyboardEvent) {
        const target = event.target as HTMLElement;
        if (!event.ctrlKey || !this.document || target.closest('.p-dialog')) return;
        if (event.key === 'Enter') {
            event.preventDefault();
            event.stopPropagation();
            this.save();
        } else if (event.key === 'ArrowUp' || event.key === 'ArrowDown') {
            event.preventDefault();
            event.stopPropagation();
            this.navigate(event.key === 'ArrowUp' ? this.document.previousId : this.document.nextId);
        }
    }

    async navigate(id: number | null) {
        if (!id || this.saving) return;
        if (this.hasChanges() && !(await this.confirmDiscard())) return;
        this.router.navigateByUrl(archiveDocumentEditUrl(id));
    }

    // Vào từ kết quả tìm thì lùi lịch sử để giữ kết quả; sang văn bản trước / sau rồi thì về hồ sơ
    back() {
        if (!this.document) return;
        if (window.history.state?.[SEARCH_BACK_STATE]) {
            window.history.back();
            return;
        }
        this.router.navigateByUrl(dossierDocumentUrl(this.document.dossierId));
    }

    openHistory() {
        if (!this.document) return;
        this._dialogService
            .open(DocumentEditLogDialogComponent, {
                header: 'Lịch sử sửa văn bản',
                width: '52rem',
                modal: true,
                closable: true,
                data: { documentId: this.document.id, docId: this.document.docId, canRestore: this.editable },
            })
            ?.onClose.subscribe((restored) => {
                if (restored) this.load(this.document!.id);
            });
    }

    openVersions() {
        if (!this.document) return;
        this._dialogService.open(DocumentVersionDialogComponent, {
            header: 'Phiên bản văn bản',
            width: '60rem',
            breakpoints: { '1024px': '95vw' },
            modal: true,
            closable: true,
            data: { documentId: this.document.id, docId: this.document.docId },
        });
    }

    save() {
        if (!this.document || !this.editable || this.saving) return;
        if (this.fieldsForm.invalid) {
            this.fieldsForm.markAllAsTouched();
            this.messageWarning('Điền đủ các trường bắt buộc');
            return;
        }
        const values = this.changedValues();
        if (!Object.keys(values).length) {
            this.messageWarning('Không có thay đổi');
            return;
        }
        const id = this.document.id;
        this.saving = true;
        this._archiveDocumentService
            .update(id, { values, reason: this.reason.value.trim() })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.saving = false;
                    if (this.isResponseSucceed(res, false, 'Đã lưu')) {
                        this.load(id);
                    } else if (res.code === ARCHIVE_EDIT_ERROR.NO_CHANGE) {
                        this.messageWarning(res.message);
                    } else {
                        this.messageError(res.message);
                    }
                },
                error: () => (this.saving = false),
            });
    }

    // Lưu lại cùng văn bản thì giữ PDF đang xem, không tải lại
    private load(id: number) {
        this.loading = true;
        this._archiveDocumentService
            .findForEdit(id)
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe({
                next: (res) => {
                    this.loading = false;
                    if (!this.isResponseSucceed(res)) return;
                    const isSameDocument = this.document?.id === res.data.id;
                    this.document = res.data;
                    this.fieldsForm = new FormGroup<Record<string, FormControl>>(
                        Object.fromEntries(
                            res.data.fields.map((field) => {
                                const control = new FormControl(toArchiveControlValue(field, field.value), field.isRequired ? archiveRequiredValidator : []);
                                if (!this.isFieldEditable(field)) control.disable();
                                return [field.code, control];
                            }),
                        ),
                    );
                    this.reason.reset('');
                    if (isSameDocument) return;
                    this.startPage = numberParam(this._activatedRoute.snapshot.queryParams, PDF_PAGE_PARAM);
                    this.pdfUrl = res.data.fileUrl;
                },
                error: () => (this.loading = false),
            });
    }

    private confirmDiscard() {
        return new Promise<boolean>((resolve) =>
            this._confirmationService.confirm({
                header: 'Bỏ thay đổi?',
                message: 'Văn bản có thay đổi chưa lưu. Sang văn bản khác thì thay đổi bị bỏ.',
                icon: 'pi pi-exclamation-triangle',
                closable: true,
                closeOnEscape: true,
                rejectButtonProps: { label: 'Ở lại', severity: 'secondary', outlined: true },
                acceptButtonProps: { label: 'Bỏ thay đổi', severity: 'danger' },
                accept: () => resolve(true),
                reject: () => resolve(false),
            }),
        );
    }
}
