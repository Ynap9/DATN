import { Component, inject, input } from '@angular/core';
import { TBL_CUSTOM_COMP_EMIT, TableEventTypes } from '@app/ui';
import { TooltipModule } from 'primeng/tooltip';
import { IArchiveDossier } from '@/models/archive-dossier.model';

// Ô mã hồ sơ: bấm mở chi tiết; chấm vàng cạnh mã khi gói AIP chưa cập nhật theo đặc tả mới
@Component({
    selector: 'app-dossier-code-cell',
    imports: [TooltipModule],
    template: `
        <button type="button" class="inline-flex cursor-pointer items-center gap-1.5 whitespace-nowrap border-0 bg-transparent p-0 text-left" (click)="open()">
            <span class="font-semibold text-[var(--app-accent)] hover:underline">{{ row().fileCode }}</span>
            @if (row().aipOutdated) {
                <span class="inline-block h-2 w-2 rounded-full bg-[var(--app-amber)]" pTooltip="AIP chưa cập nhật"></span>
            }
        </button>
    `,
})
export class DossierCodeCellComponent {
    private readonly _emit = inject(TBL_CUSTOM_COMP_EMIT);

    row = input.required<IArchiveDossier>();
    rowIndex = input<number>(0);
    data = input<unknown>();

    open() {
        this._emit.emit({ type: TableEventTypes.CELL_CLICK, row: this.row() });
    }
}
