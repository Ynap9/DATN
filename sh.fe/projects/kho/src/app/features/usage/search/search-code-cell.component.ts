import { Component, inject, input } from '@angular/core';
import { TBL_CUSTOM_COMP_EMIT, TableEventTypes } from '@app/ui';
import { IViewPublicDossier } from '@/models/archive-search.model';

// Ô mã hồ sơ ở kết quả tra cứu: bấm mở trang hồ sơ
@Component({
    selector: 'app-search-code-cell',
    template: `
        <button type="button" class="cursor-pointer whitespace-nowrap border-0 bg-transparent p-0 text-left" (click)="open()">
            <span class="font-semibold text-[var(--app-accent)] hover:underline">{{ row().fileCode }}</span>
        </button>
    `,
})
export class SearchCodeCellComponent {
    private readonly _emit = inject(TBL_CUSTOM_COMP_EMIT);

    row = input.required<IViewPublicDossier>();
    rowIndex = input<number>(0);
    data = input<unknown>();

    open() {
        this._emit.emit({ type: TableEventTypes.CELL_CLICK, row: this.row() });
    }
}
