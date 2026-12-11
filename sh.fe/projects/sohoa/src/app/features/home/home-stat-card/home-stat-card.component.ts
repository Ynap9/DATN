import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { formatPercent, formatPoints } from '@/shared/utils/number-format';
import { HomeIconTone } from '../home.constants';

@Component({
    selector: 'app-home-stat-card',
    imports: [NgTemplateOutlet],
    templateUrl: './home-stat-card.component.html',
    styleUrl: './home-stat-card.component.scss',
    host: { '[class.is-placeholder]': 'placeholder()', '[class.is-delta-beside]': 'deltaBesideValue()' },
})
export class HomeStatCardComponent {
    label = input.required<string>();
    icon = input.required<string>();
    value = input.required<string>();
    unit = input('');
    // Có màu thì icon nằm trong ô vuông tô màu; null giữ icon nhỏ cạnh nhãn
    iconTone = input<HomeIconTone | null>(null);
    // Thẻ chưa có dữ liệu: viền đứt, số mờ
    placeholder = input(false);
    // Chênh lệch so với kỳ trước; null thì ẩn nhãn
    delta = input<number | null>(null);
    deltaUnit = input<'point' | 'percent'>('point');
    // Nhãn chênh lệch nằm cuối hàng số thay vì cạnh tiêu đề, nhường chỗ cho tiêu đề khi thẻ hẹp
    deltaBesideValue = input(false);

    readonly deltaText = computed(() => {
        const delta = this.delta() ?? 0;
        const amount = this.deltaUnit() === 'point' ? formatPoints(Math.abs(delta)) : formatPercent(Math.abs(delta));
        // Không đổi so với kỳ trước thì không có mũi tên
        return delta === 0 ? amount : `${delta < 0 ? '▼' : '▲'} ${amount}`;
    });
}
