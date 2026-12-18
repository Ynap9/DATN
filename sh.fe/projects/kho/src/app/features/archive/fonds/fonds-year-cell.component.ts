import { Component, input } from '@angular/core';

// Ô Thời gian tài liệu: năm sớm – muộn nhất tự tính từ hồ sơ; phông chưa có hồ sơ thì chữ mờ
@Component({
    selector: 'app-fonds-year-cell',
    template: `
        @if (row().fromYear) {
            <span class="whitespace-nowrap">{{ row().fromYear === row().toYear ? row().fromYear : row().fromYear + ' – ' + row().toYear }}</span>
        } @else {
            <span class="whitespace-nowrap text-muted-color">Chưa có hồ sơ</span>
        }
    `,
})
export class FondsYearCellComponent {
    row = input.required<{ fromYear: number | null; toYear: number | null }>();
    rowIndex = input<number>(0);
    data = input<unknown>();
}
