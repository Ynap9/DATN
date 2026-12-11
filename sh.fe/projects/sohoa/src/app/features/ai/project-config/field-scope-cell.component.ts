import { Component, input } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SelectModule } from 'primeng/select';
import { FIELD_SCOPE_OPTIONS } from '@/shared/constants/project-ai-config.constants';

export interface IFieldScopeRow {
    id: number;
    name: string;
    key: string;
    scope: string;
    isLocked: boolean;
}

// Ô CUSTOM_COMP: sửa thẳng row.scope, màn cha đọc lại khi Lưu
@Component({
    selector: 'app-field-scope-cell',
    imports: [FormsModule, SelectModule],
    template: `<p-select class="w-full max-w-[260px]" appendTo="body" [options]="options" optionLabel="label" optionValue="value" [disabled]="row().isLocked" [(ngModel)]="row().scope" />`,
})
export class FieldScopeCellComponent {
    row = input.required<IFieldScopeRow>();
    rowIndex = input<number>();
    data = input<unknown>();

    readonly options = FIELD_SCOPE_OPTIONS;
}
