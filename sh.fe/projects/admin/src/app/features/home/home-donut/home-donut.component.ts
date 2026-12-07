import { DOCUMENT } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { ChartData, ChartOptions } from 'chart.js';
import { ChartModule } from 'primeng/chart';
import { readCssVar } from '@/shared/utils/css-var';
import { formatNumber, formatPercent, toPercent } from '@/shared/utils/number-format';
import { IHomeDonutPart } from '../home.constants';

// Nét vòng khoảng 1/7 đường kính (150px → ~22px); khe giữa các phần vẽ bằng viền cùng màu nền thẻ
const DONUT_CUTOUT = '70%';
const DONUT_GAP_WIDTH = 2;

@Component({
    selector: 'app-home-donut',
    imports: [ChartModule],
    templateUrl: './home-donut.component.html',
    styleUrl: './home-donut.component.scss',
    host: { '[class.is-horizontal]': 'horizontal()' },
})
export class HomeDonutComponent {
    // Token --app-* khai ở :root; đọc trên phần tử của khối thì ra rỗng khi khối chưa gắn vào DOM (lần tải đầu)
    private readonly _root = inject(DOCUMENT).documentElement;

    parts = input.required<IHomeDonutPart[]>();
    centerValue = input.required<string>();
    centerLabel = input.required<string>();
    // Vòng bên trái, chú thích bên phải; mặc định xếp dọc
    horizontal = input(false);

    readonly formatNumber = formatNumber;

    readonly total = computed(() => this.parts().reduce((sum, part) => sum + part.value, 0));

    readonly legend = computed(() =>
        this.parts().map((part) => ({ ...part, percent: formatPercent(toPercent(part.value, this.total())) })),
    );

    // Tổng 0 thì vẽ vòng xám trơn để khối không trống
    readonly chartData = computed<ChartData<'doughnut'>>(() => {
        const isEmpty = !this.total();
        return {
            labels: this.parts().map((part) => part.label),
            datasets: [
                {
                    data: isEmpty ? [1] : this.parts().map((part) => part.value),
                    backgroundColor: isEmpty
                        ? [readCssVar(this._root, '--app-line')]
                        : this.parts().map((part) => readCssVar(this._root, part.color)),
                    borderWidth: isEmpty ? 0 : DONUT_GAP_WIDTH,
                    borderColor: readCssVar(this._root, '--app-surface'),
                    hoverBorderColor: readCssVar(this._root, '--app-surface'),
                },
            ],
        };
    });

    readonly chartOptions = computed<ChartOptions<'doughnut'>>(() => ({
        maintainAspectRatio: false,
        cutout: DONUT_CUTOUT,
        plugins: {
            legend: { display: false },
            tooltip: {
                enabled: !!this.total(),
                callbacks: { label: (item) => `${item.label}: ${formatNumber(item.parsed)}` },
            },
        },
    }));
}
