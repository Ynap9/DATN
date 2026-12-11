import { Component, computed, input } from '@angular/core';
import { formatNumber } from '@/shared/utils/number-format';
import { HOME_HIGHLIGHT_RANKS, IHomeBarItem } from '../home.constants';

@Component({
    selector: 'app-home-bar-list',
    templateUrl: './home-bar-list.component.html',
    styleUrl: './home-bar-list.component.scss',
    host: { '[class.is-ranked]': 'ranked()' },
})
export class HomeBarListComponent {
    items = input.required<IHomeBarItem[]>();
    emptyText = input.required<string>();
    // Tên token --app-* của thanh
    color = input('--app-accent');
    // Thêm cột số thứ hạng, các dòng giãn đều theo chiều cao khối
    ranked = input(false);

    readonly formatNumber = formatNumber;
    readonly highlightRanks = HOME_HIGHLIGHT_RANKS;

    // Thanh dài nhất là dòng có giá trị lớn nhất
    readonly rows = computed(() => {
        const max = Math.max(0, ...this.items().map((item) => item.value));
        return this.items().map((item) => ({ ...item, width: max ? (item.value / max) * 100 : 0 }));
    });
}
