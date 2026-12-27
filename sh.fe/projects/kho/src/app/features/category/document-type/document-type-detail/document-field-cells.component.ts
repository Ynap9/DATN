import { Component, Directive, input } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CheckboxModule } from 'primeng/checkbox';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';
import { DOCUMENT_FIELD_MAX_LENGTH } from '@/shared/constants/category.constants';
import { DocumentFieldRow } from './document-field-row';

type FieldFlag = 'allowEdit' | 'showOnTable' | 'searchable';

// Ô CUSTOM_COMP của DataTable sửa thẳng vào dòng; màn chi tiết so dòng với bản đã tải để biết còn thay đổi chưa lưu
@Component({
    selector: 'app-document-field-label-cell',
    imports: [FormsModule, InputTextModule],
    template: `
        @if (row().readOnly) {
            {{ row().label }}
        } @else {
            <input pInputText class="w-full" [maxlength]="maxLength" [(ngModel)]="row().label" [class.ng-invalid]="!row().label.trim()"
                [class.ng-dirty]="!row().label.trim()" />
        }
    `,
})
export class DocumentFieldLabelCellComponent {
    readonly maxLength = DOCUMENT_FIELD_MAX_LENGTH.LABEL;
    row = input.required<DocumentFieldRow>();
    rowIndex = input<number>();
    data = input<unknown>();
}

// Template chung của 3 ô cờ; mỗi lớp con chỉ khai cờ nó sửa vì ô CUSTOM_COMP không nhận tên cột
const FLAG_CELL_TEMPLATE = `
    <span class="inline-flex justify-center w-full" [pTooltip]="lockedReason() ?? ''" tooltipPosition="top">
        <p-checkbox [binary]="true" [(ngModel)]="row()[flag]" [disabled]="row().readOnly || !!lockedReason()" />
    </span>
`;

@Directive()
abstract class DocumentFieldFlagCell {
    abstract readonly flag: FieldFlag;
    row = input.required<DocumentFieldRow>();
    rowIndex = input<number>();
    data = input<unknown>();

    lockedReason(): string | null {
        return null;
    }
}

@Component({ selector: 'app-document-field-allow-edit-cell', imports: [FormsModule, CheckboxModule, TooltipModule], template: FLAG_CELL_TEMPLATE })
export class DocumentFieldAllowEditCellComponent extends DocumentFieldFlagCell {
    readonly flag = 'allowEdit';

    override lockedReason() {
        return this.row().canEditFlagAllowEdit ? null : 'Trường do gói quyết định (mã định danh, loại văn bản, chế độ sử dụng) nên không cho sửa';
    }
}

@Component({ selector: 'app-document-field-show-on-table-cell', imports: [FormsModule, CheckboxModule, TooltipModule], template: FLAG_CELL_TEMPLATE })
export class DocumentFieldShowOnTableCellComponent extends DocumentFieldFlagCell {
    readonly flag = 'showOnTable';
}

@Component({ selector: 'app-document-field-searchable-cell', imports: [FormsModule, CheckboxModule, TooltipModule], template: FLAG_CELL_TEMPLATE })
export class DocumentFieldSearchableCellComponent extends DocumentFieldFlagCell {
    readonly flag = 'searchable';
}
