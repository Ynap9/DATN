import { Component, computed, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SelectButtonModule } from 'primeng/selectbutton';
import { HOME_TOKEN_TAB, HOME_TOKEN_TAB_OPTIONS, HomeTokenTab, IHomeChartSeries } from '../home.constants';

// Hệ thống chưa ghi log gọi AI nên khối chỉ có khung và trạng thái trống; series dành cho lúc có dữ liệu token
@Component({
    selector: 'app-home-token-card',
    imports: [FormsModule, SelectButtonModule],
    templateUrl: './home-token-card.component.html',
    styleUrl: './home-token-card.component.scss',
})
export class HomeTokenCardComponent {
    series = input<IHomeChartSeries[] | null>(null);

    readonly tabOptions = HOME_TOKEN_TAB_OPTIONS;
    readonly tab = signal<HomeTokenTab>(HOME_TOKEN_TAB.BY_DAY);

    readonly isEmpty = computed(() => !this.series()?.length);
}
