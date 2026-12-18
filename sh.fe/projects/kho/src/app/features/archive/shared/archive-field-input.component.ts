import { Component, computed, input } from '@angular/core';
import { AbstractControl, FormControl, ValidationErrors } from '@angular/forms';
import { SharedImports } from '@app/ui';
import { DatePickerModule } from 'primeng/datepicker';
import { KeyFilterModule } from 'primeng/keyfilter';
import { MultiSelectModule } from 'primeng/multiselect';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';
import { ARCHIVE_BOOLEAN_OPTIONS, ARCHIVE_FIELD_DATA_TYPE, ARCHIVE_FILTER_DATE_FORMAT, ARCHIVE_LONG_TEXT_LENGTH, formatFilterDate, parseFilterDate } from '@/shared/constants/archive.constants';

// Phần chung của trường hồ sơ / văn bản đủ để dựng ô nhập
export interface IArchiveEditableField {
    code: string;
    dataType: number;
    codeGroup: string | null;
    allowMultipleValues: boolean;
    maxLength: number | null;
    value: string | null;
    codes: { code: string; name: string }[];
}

// Giá trị thô (dd/MM/yyyy, "01", "01,02") → giá trị của ô
export function toArchiveControlValue(field: IArchiveEditableField, raw: string | null) {
    if (field.dataType === ARCHIVE_FIELD_DATA_TYPE.DATE) return parseFilterDate(raw);
    if (field.codeGroup && field.allowMultipleValues) return raw ? raw.split(',').map((code) => code.trim()) : [];
    // Ô chọn trống phải là null, chuỗi rỗng bị coi là đã chọn nên vẫn hiện nút xoá
    if (field.codeGroup || field.dataType === ARCHIVE_FIELD_DATA_TYPE.BOOLEAN) return raw || null;
    return raw ?? '';
}

// Giá trị của ô → giá trị thô gửi BE
export function toArchiveRawValue(field: IArchiveEditableField, value: unknown) {
    if (field.dataType === ARCHIVE_FIELD_DATA_TYPE.DATE) return formatFilterDate(value as Date | null) ?? '';
    if (Array.isArray(value)) return value.join(',');
    return String(value ?? '').trim();
}

// Bắt buộc nhập: chuỗi chỉ có dấu cách, mảng rỗng cũng tính là trống (BE cắt khoảng trắng rồi mới kiểm)
export function archiveRequiredValidator(control: AbstractControl): ValidationErrors | null {
    const value = control.value;
    const isEmpty = value === null || value === undefined || (typeof value === 'string' && !value.trim()) || (Array.isArray(value) && !value.length);
    return isEmpty ? { required: true } : null;
}

// Một ô nhập theo kiểu trường: danh mục (chọn một / nhiều), có / không, ngày, số nguyên, chữ (dài thì textarea); khoá theo FormControl.disable()
@Component({
    selector: 'app-archive-field-input',
    imports: [SharedImports, SelectModule, MultiSelectModule, DatePickerModule, KeyFilterModule, TextareaModule],
    template: `
        @let item = field();
        @if (item.codeGroup && item.allowMultipleValues) {
            <p-multiselect [inputId]="inputId()" [formControl]="control()" [options]="options()" optionLabel="label" optionValue="value" appendTo="body"
                [filter]="options().length > 10" display="chip" styleClass="w-full" />
        } @else if (item.codeGroup) {
            <p-select [inputId]="inputId()" [formControl]="control()" [options]="options()" optionLabel="label" optionValue="value" appendTo="body"
                [filter]="options().length > 10" [showClear]="true" styleClass="w-full" />
        } @else if (item.dataType === dataTypes.BOOLEAN) {
            <p-select [inputId]="inputId()" [formControl]="control()" [options]="booleanOptions" optionLabel="label" optionValue="value" appendTo="body"
                [showClear]="true" styleClass="w-full" />
        } @else if (item.dataType === dataTypes.DATE) {
            <p-datepicker [inputId]="inputId()" [formControl]="control()" [dateFormat]="dateFormat" [showIcon]="true" appendTo="body" styleClass="w-full"
                [fluid]="true" />
        } @else if (item.dataType === dataTypes.NUMBER) {
            <input pInputText [id]="inputId()" [formControl]="control()" pKeyFilter="int" class="w-full" />
        } @else if ((item.maxLength ?? 0) > longTextLength) {
            <textarea pTextarea [id]="inputId()" [formControl]="control()" [attr.maxlength]="item.maxLength" rows="2" [autoResize]="true" class="w-full"></textarea>
        } @else {
            <input pInputText [id]="inputId()" [formControl]="control()" [attr.maxlength]="item.maxLength" class="w-full" />
        }
    `,
})
export class ArchiveFieldInputComponent {
    readonly field = input.required<IArchiveEditableField>();
    readonly control = input.required<FormControl>();
    readonly inputId = input<string>('');

    readonly dataTypes = ARCHIVE_FIELD_DATA_TYPE;
    readonly booleanOptions = ARCHIVE_BOOLEAN_OPTIONS;
    readonly dateFormat = ARCHIVE_FILTER_DATE_FORMAT;
    readonly longTextLength = ARCHIVE_LONG_TEXT_LENGTH;

    // Mã "01 · Tên"; giá trị cũ không còn trong danh mục vẫn hiện để không mất khi mở ô
    readonly options = computed(() => {
        const field = this.field();
        const options = field.codes.map((item) => ({ value: item.code, label: `${item.code} · ${item.name}` }));
        const current = field.value ? (field.allowMultipleValues ? field.value.split(',').map((code) => code.trim()) : [field.value]) : [];
        for (const code of current) {
            if (!options.some((option) => option.value === code)) options.push({ value: code, label: code });
        }
        return options;
    });
}
