import { Component, input } from '@angular/core';
import { IViewFondsGroup } from '@/models/fonds.model';

// Ô tên nhóm: thụt lề theo cấp, số nhóm đậm, nhãn "Hệ thống" ở nhóm Chưa phân loại
@Component({
    selector: 'app-fonds-group-name-cell',
    template: `
        <span class="flex items-center gap-2" [style.padding-left.rem]="(row().level - 1) * 1.5">
            @if (row().number) {
                <b class="whitespace-nowrap">{{ row().number }}</b>
            }
            <span [class.font-semibold]="row().level === 1">{{ row().name }}</span>
            @if (row().isSystem) {
                <span class="rounded-full bg-[var(--app-line)] px-2 py-0.5 text-xs text-muted-color">Hệ thống</span>
            }
        </span>
    `,
})
export class FondsGroupNameCellComponent {
    row = input.required<IViewFondsGroup>();
    rowIndex = input<number>(0);
    data = input<unknown>();
}
