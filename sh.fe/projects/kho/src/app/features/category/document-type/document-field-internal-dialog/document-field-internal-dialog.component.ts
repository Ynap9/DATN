import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { AppInputNumberComponent, AppInputTextComponent, AppSelectComponent, BaseComponent, SharedImports } from '@app/ui';
import { CheckboxModule } from 'primeng/checkbox';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { finalize } from 'rxjs';
import { ISaveInternalField, IViewDocumentField } from '@/models/document-type.model';
import { DocumentTypeService } from '@/services/document-type.service';
import { DOCUMENT_FIELD_CODE_PATTERN, DOCUMENT_FIELD_DATA_TYPE, DOCUMENT_FIELD_MAX_LENGTH, DOCUMENT_INTERNAL_DATA_TYPES } from '@/shared/constants/category.constants';

// Ô nhập chung chỉ hiện câu ở lỗi errorMessage nên lỗi mẫu mã phải mang câu theo
function fieldCodeValidator(control: AbstractControl<string>): ValidationErrors | null {
    return !control.value || DOCUMENT_FIELD_CODE_PATTERN.test(control.value)
        ? null
        : { errorMessage: 'Chữ Latin không dấu dạng camelCase, bắt đầu bằng chữ thường, ví dụ soSoDangKy' };
}

// Gợi ý mã từ tên hiển thị: bỏ dấu, ghép các từ dạng camelCase ("Số sổ đăng ký" → "soSoDangKy"); mã phải bắt đầu bằng chữ
function suggestFieldCode(label: string): string {
    const words = label
        .normalize('NFD')
        .replace(/[\u0300-\u036f]/g, '')
        .replace(/[đĐ]/g, 'd')
        .split(/[^A-Za-z0-9]+/)
        .filter(Boolean);
    const code = words.map((word, index) => (index === 0 ? word.toLowerCase() : word[0].toUpperCase() + word.slice(1).toLowerCase())).join('');
    return code.replace(/^[0-9]+/, '').slice(0, DOCUMENT_FIELD_MAX_LENGTH.CODE);
}

// Thêm / sửa trường nội bộ của một loại văn bản. Mã tự gợi ý theo tên khi thêm, tới khi người dùng tự sửa mã;
// trường đã có dữ liệu thì BE chặn đổi mã / kiểu (4104)
@Component({
    selector: 'app-document-field-internal-dialog',
    imports: [SharedImports, AppInputTextComponent, AppInputNumberComponent, AppSelectComponent, CheckboxModule],
    templateUrl: './document-field-internal-dialog.component.html',
})
export class DocumentFieldInternalDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);
    private readonly _documentTypeService = inject(DocumentTypeService);
    private readonly _destroyRef = inject(DestroyRef);

    readonly documentTypeId: number = this._config.data.documentTypeId;
    readonly documentTypeLabel: string = this._config.data.documentTypeLabel;
    readonly field: IViewDocumentField | undefined = this._config.data.field;
    readonly dataTypes = DOCUMENT_INTERNAL_DATA_TYPES;
    readonly maxLength = DOCUMENT_FIELD_MAX_LENGTH;

    submitting = false;
    private _codeTouched = !!this.field;

    override form = new FormGroup({
        label: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        code: new FormControl('', { nonNullable: true, validators: [Validators.required, fieldCodeValidator] }),
        dataType: new FormControl<number>(DOCUMENT_FIELD_DATA_TYPE.TEXT, { nonNullable: true, validators: [Validators.required] }),
        maxLength: new FormControl<number | null>(null, [Validators.required, Validators.min(1), Validators.max(DOCUMENT_FIELD_MAX_LENGTH.TEXT)]),
        allowEdit: new FormControl(true, { nonNullable: true }),
        showOnTable: new FormControl(false, { nonNullable: true }),
        searchable: new FormControl(false, { nonNullable: true }),
    });

    get isText() {
        return this.form.controls.dataType.value === DOCUMENT_FIELD_DATA_TYPE.TEXT;
    }

    override ngOnInit(): void {
        if (this.field) {
            this.form.patchValue({
                label: this.field.label,
                code: this.field.code,
                dataType: this.field.dataType ?? DOCUMENT_FIELD_DATA_TYPE.TEXT,
                maxLength: this.field.maxLength,
                allowEdit: this.field.allowEdit,
                showOnTable: this.field.showOnTable,
                searchable: this.field.searchable,
            });
        }
        this.toggleMaxLength();
        this.form.controls.dataType.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe(() => this.toggleMaxLength());
        this.form.controls.label.valueChanges.pipe(takeUntilDestroyed(this._destroyRef)).subscribe((label) => {
            if (!this._codeTouched) this.form.controls.code.setValue(suggestFieldCode(label));
        });
    }

    // Gõ tay vào ô mã thì thôi gợi ý theo tên; xoá trắng ô mã thì gợi ý lại
    onCodeInput() {
        this._codeTouched = !!this.form.controls.code.value;
    }

    close() {
        this._ref.close(false);
    }

    onSubmit() {
        if (this.isFormInvalid()) return;

        const value = this.form.getRawValue();
        const body: ISaveInternalField = {
            code: value.code.trim(),
            label: value.label.trim(),
            dataType: value.dataType,
            maxLength: this.isText ? value.maxLength : null,
            allowEdit: value.allowEdit,
            showOnTable: value.showOnTable,
            searchable: value.searchable,
        };
        const request = this.field
            ? this._documentTypeService.updateInternalField(this.field.id, body)
            : this._documentTypeService.createInternalField(this.documentTypeId, body);

        this.submitting = true;
        request
            .pipe(
                finalize(() => (this.submitting = false)),
                takeUntilDestroyed(this._destroyRef),
            )
            .subscribe((res) => {
                if (this.isResponseSucceed(res, true, this.field ? 'Đã cập nhật trường nội bộ' : 'Đã thêm trường nội bộ')) {
                    this._ref.close(true);
                }
            });
    }

    // Độ dài tối đa chỉ có ở kiểu Chuỗi; kiểu khác thì tắt ô để không chặn Lưu
    private toggleMaxLength() {
        const control = this.form.controls.maxLength;
        if (this.isText) {
            control.enable({ emitEvent: false });
        } else {
            control.disable({ emitEvent: false });
        }
    }
}
