import { Component, input } from '@angular/core';
import { IDisposalListItem } from '@/models/disposal-list.model';

// Tiêu đề / trích yếu, dưới là số tài liệu, số trang và ghi chú của dòng danh mục
@Component({
    selector: 'app-disposal-title-cell',
    template: `
        <div>{{ row().title }}</div>
        @if (row().sizeText) {
            <div class="text-xs text-muted-color">{{ row().sizeText }}</div>
        }
        @if (row().note) {
            <div class="text-xs text-muted-color">Ghi chú: {{ row().note }}</div>
        }
    `,
})
export class DisposalTitleCellComponent {
    row = input.required<IDisposalListItem & { sizeText: string }>();
    rowIndex = input<number>(0);
    data = input<unknown>();
}
