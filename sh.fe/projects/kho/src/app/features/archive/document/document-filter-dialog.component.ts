import { Component, inject } from '@angular/core';
import { BaseComponent, SharedImports } from '@app/ui';
import { DatePickerModule } from 'primeng/datepicker';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { IArchiveDocumentCondition, IArchiveFilterField } from '@/models/archive-document.model';
import {
    ARCHIVE_FIELD_DATA_TYPE,
    ARCHIVE_FILTER_DATE_FORMAT,
    ARCHIVE_OPERATOR,
    ARCHIVE_OPERATOR_LABELS,
    formatFilterDate,
    parseFilterDate,
} from '@/shared/constants/archive.constants';

// Một dòng đang sửa: ngày giữ Date để dùng ô chọn ngày, áp dụng mới đổi ra dd/MM/yyyy
interface IConditionRow {
    fieldCode: string | null;
    operator: string | null;
    value: string | null;
    fromDate: Date | null;
    toDate: Date | null;
    from: number | null;
    to: number | null;
    number: number | null;
}

// Hộp Lọc theo trường: nhiều dòng Trường | Điều kiện | Giá trị, ô giá trị đổi theo kiểu trường; đóng trả danh sách điều kiện
@Component({
    selector: 'app-document-filter-dialog',
    imports: [SharedImports, SelectModule, DatePickerModule, InputNumberModule],
    templateUrl: './document-filter-dialog.component.html',
})
export class DocumentFilterDialogComponent extends BaseComponent {
    private readonly _ref = inject(DynamicDialogRef);
    private readonly _config = inject(DynamicDialogConfig);

    readonly fields: IArchiveFilterField[] = this._config.data.fields;
    readonly hasDocumentType: boolean = this._config.data.hasDocumentType;
    readonly dataTypes = ARCHIVE_FIELD_DATA_TYPE;
    readonly operators = ARCHIVE_OPERATOR;
    readonly dateFormat = ARCHIVE_FILTER_DATE_FORMAT;
    readonly booleanOptions = [
        { code: '1', name: 'Có' },
        { code: '0', name: 'Không' },
    ];

    rows: IConditionRow[] = (this._config.data.conditions as IArchiveDocumentCondition[]).map((condition) => this.toRow(condition));

    override ngOnInit(): void {
        if (!this.rows.length) this.addRow();
    }

    field(row: IConditionRow) {
        return this.fields.find((field) => field.code === row.fieldCode) ?? null;
    }

    // Toán tử theo kiểu trường: danh mục / có-không bằng, ngày trong khoảng, số bằng / trong khoảng, chữ chứa / bằng
    operatorOptions(row: IConditionRow) {
        const field = this.field(row);
        if (!field) return [];
        let values: string[];
        if (field.codeGroup || field.dataType === ARCHIVE_FIELD_DATA_TYPE.BOOLEAN) values = [ARCHIVE_OPERATOR.EQUALS];
        else if (field.dataType === ARCHIVE_FIELD_DATA_TYPE.DATE) values = [ARCHIVE_OPERATOR.BETWEEN];
        else if (field.dataType === ARCHIVE_FIELD_DATA_TYPE.NUMBER) values = [ARCHIVE_OPERATOR.EQUALS, ARCHIVE_OPERATOR.BETWEEN];
        else values = [ARCHIVE_OPERATOR.CONTAINS, ARCHIVE_OPERATOR.EQUALS];
        return values.map((value) => ({ value, label: ARCHIVE_OPERATOR_LABELS[value] }));
    }

    codeOptions(row: IConditionRow) {
        const field = this.field(row);
        if (!field) return [];
        const codes = field.dataType === ARCHIVE_FIELD_DATA_TYPE.BOOLEAN && !field.codeGroup ? this.booleanOptions : field.codes;
        return codes.map((code) => ({ value: code.code, label: field.codeGroup ? `${code.code} · ${code.name}` : code.name }));
    }

    isCode(row: IConditionRow) {
        const field = this.field(row);
        return !!field && (!!field.codeGroup || field.dataType === ARCHIVE_FIELD_DATA_TYPE.BOOLEAN);
    }

    onFieldChange(row: IConditionRow) {
        row.operator = this.operatorOptions(row)[0]?.value ?? null;
        row.value = null;
        row.fromDate = row.toDate = null;
        row.from = row.to = row.number = null;
    }

    addRow() {
        this.rows = [...this.rows, { fieldCode: null, operator: null, value: null, fromDate: null, toDate: null, from: null, to: null, number: null }];
    }

    removeRow(index: number) {
        this.rows = this.rows.filter((_, i) => i !== index);
    }

    clear() {
        this._ref.close([]);
    }

    // Bỏ dòng chưa đủ giá trị; BE kiểm lại kiểu và toán tử
    apply() {
        const conditions: IArchiveDocumentCondition[] = [];
        for (const row of this.rows) {
            const field = this.field(row);
            if (!field || !row.operator) continue;
            const condition = this.toCondition(row, field);
            if (condition) conditions.push(condition);
        }
        this._ref.close(conditions);
    }

    private toCondition(row: IConditionRow, field: IArchiveFilterField): IArchiveDocumentCondition | null {
        const base = { fieldCode: field.code, operator: row.operator! };
        if (field.dataType === ARCHIVE_FIELD_DATA_TYPE.DATE && !field.codeGroup) {
            const from = formatFilterDate(row.fromDate);
            const to = formatFilterDate(row.toDate);
            return from || to ? { ...base, from, to } : null;
        }
        if (field.dataType === ARCHIVE_FIELD_DATA_TYPE.NUMBER && !field.codeGroup) {
            if (row.operator === ARCHIVE_OPERATOR.EQUALS) return row.number !== null ? { ...base, value: String(row.number) } : null;
            return row.from !== null || row.to !== null ? { ...base, from: row.from?.toString() ?? null, to: row.to?.toString() ?? null } : null;
        }
        const value = row.value?.trim();
        return value ? { ...base, value } : null;
    }

    private toRow(condition: IArchiveDocumentCondition): IConditionRow {
        const field = this.fields.find((item) => item.code === condition.fieldCode);
        const isNumber = field?.dataType === ARCHIVE_FIELD_DATA_TYPE.NUMBER && !field.codeGroup;
        return {
            fieldCode: condition.fieldCode,
            operator: condition.operator,
            value: isNumber ? null : (condition.value ?? null),
            fromDate: parseFilterDate(condition.from),
            toDate: parseFilterDate(condition.to),
            from: isNumber && condition.from ? Number(condition.from) : null,
            to: isNumber && condition.to ? Number(condition.to) : null,
            number: isNumber && condition.value ? Number(condition.value) : null,
        };
    }
}
