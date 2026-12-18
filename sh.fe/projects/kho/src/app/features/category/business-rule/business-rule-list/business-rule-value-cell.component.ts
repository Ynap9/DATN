import { Component, inject, input } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TBL_CUSTOM_COMP_EMIT } from '@app/ui';
import { ButtonModule } from 'primeng/button';
import { InputNumberModule } from 'primeng/inputnumber';
import { TooltipModule } from 'primeng/tooltip';
import { IViewBusinessRule } from '@/models/business-rule.model';
import { BUSINESS_RULE_VALUE } from '@/shared/constants/category.constants';

export type BusinessRuleRow = IViewBusinessRule & {
    valueText: string;
    isRatio: boolean;
    editing: boolean;
    draft: number | null;
    saving: boolean;
};

export const BUSINESS_RULE_ROW_ACTIONS = {
    EDIT: 'edit',
    SAVE: 'save',
    CANCEL: 'cancel',
} as const;

// Ô Giá trị: xem thì số + đơn vị nhỏ bên cạnh; đang sửa thì ô số với Lưu / Huỷ ngay trên dòng
@Component({
    selector: 'app-business-rule-value-cell',
    imports: [FormsModule, ButtonModule, InputNumberModule, TooltipModule],
    template: `
        @if (row().editing) {
            <span class="flex items-center gap-2">
                <p-inputnumber
                    [(ngModel)]="row().draft"
                    [min]="row().isRatio ? 0 : limit.INTEGER_MIN"
                    [max]="row().isRatio ? limit.RATIO_MAX : limit.INTEGER_MAX"
                    [minFractionDigits]="0"
                    [maxFractionDigits]="row().isRatio ? limit.RATIO_FRACTION_DIGITS : 0"
                    [useGrouping]="false"
                    locale="vi-VN"
                    [inputStyle]="{ width: '7rem' }"
                    (keydown.enter)="emit(actions.SAVE)"
                    (keydown.escape)="emit(actions.CANCEL)"
                />
                @if (row().unit) {
                    <span class="whitespace-nowrap text-xs text-muted-color">{{ row().unit }}</span>
                }
                <p-button icon="pi pi-check" size="small" pTooltip="Lưu" [loading]="row().saving" (onClick)="emit(actions.SAVE)" />
                <p-button icon="pi pi-times" size="small" severity="secondary" [outlined]="true" pTooltip="Huỷ" [disabled]="row().saving"
                    (onClick)="emit(actions.CANCEL)" />
            </span>
        } @else {
            <span class="whitespace-nowrap">
                <b>{{ row().valueText }}</b>
                @if (row().unit) {
                    <span class="ml-1 text-xs text-muted-color">{{ row().unit }}</span>
                }
            </span>
        }
    `,
})
export class BusinessRuleValueCellComponent {
    private readonly _emit = inject(TBL_CUSTOM_COMP_EMIT);

    readonly limit = BUSINESS_RULE_VALUE;
    readonly actions = BUSINESS_RULE_ROW_ACTIONS;

    row = input.required<BusinessRuleRow>();
    rowIndex = input<number>(0);
    data = input<unknown>();

    emit(type: string) {
        this._emit.emit({ type, row: this.row() });
    }
}
