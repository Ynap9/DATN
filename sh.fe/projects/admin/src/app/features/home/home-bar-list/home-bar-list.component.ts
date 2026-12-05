import { Component, computed, input } from '@angular/core';
import { formatNumber } from '@/shared/utils/number-format';
import { IHomeBarItem } from '../home.constants';

@Component({
    selector: 'app-home-bar-list',
    templateUrl: './home-bar-list.component.html',
    styleUrl: './home-bar-list.component.scss',
})
export class HomeBarListComponent {
    items = input.required<IHomeBarItem[]>();
    emptyText = input.required<string>();
    // Tên token --app-* của thanh
    color = input('--app-accent');

    readonly formatNumber = formatNumber;

    // Thanh dài nhất là dòng có giá trị lớn nhất
    readonly rows = computed(() => {
        const max = Math.max(0, ...this.items().map((item) => item.value));
        return this.items().map((item) => ({ ...item, width: max ? (item.value / max) * 100 : 0 }));
    });
}
