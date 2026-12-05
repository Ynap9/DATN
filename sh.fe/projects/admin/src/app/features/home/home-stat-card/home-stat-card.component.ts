import { Component, computed, input } from '@angular/core';
import { formatPercent, formatPoints } from '@/shared/utils/number-format';

@Component({
    selector: 'app-home-stat-card',
    templateUrl: './home-stat-card.component.html',
    styleUrl: './home-stat-card.component.scss',
})
export class HomeStatCardComponent {
    label = input.required<string>();
    icon = input.required<string>();
    value = input.required<string>();
    unit = input('');
    // Chênh lệch so với kỳ trước; null thì ẩn nhãn
    delta = input<number | null>(null);
    deltaUnit = input<'point' | 'percent'>('point');

    readonly deltaText = computed(() => {
        const delta = this.delta() ?? 0;
        const amount = this.deltaUnit() === 'point' ? formatPoints(Math.abs(delta)) : formatPercent(Math.abs(delta));
        // Không đổi so với kỳ trước thì không có mũi tên
        return delta === 0 ? amount : `${delta < 0 ? '▼' : '▲'} ${amount}`;
    });
}
