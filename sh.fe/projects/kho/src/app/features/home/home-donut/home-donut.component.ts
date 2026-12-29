import { DOCUMENT } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { ChartData, ChartOptions } from 'chart.js';
import { ChartModule } from 'primeng/chart';
import { IHomePart } from '@/models/dashboard.model';
import { readCssVar } from '@/shared/utils/css-var';

const DONUT_CUTOUT = '70%';
const DONUT_GAP_WIDTH = 2;

@Component({
    selector: 'app-home-donut',
    imports: [ChartModule],
    templateUrl: './home-donut.component.html',
    styleUrl: './home-donut.component.scss',
})
export class HomeDonutComponent {
    // Token --app-* khai ở :root; đọc trên phần tử của khối thì ra rỗng khi khối chưa gắn vào DOM (lần tải đầu)
    private readonly _root = inject(DOCUMENT).documentElement;

    parts = input.required<IHomePart[]>();
    centerLabel = input.required<string>();

    readonly total = computed(() => this.parts().reduce((sum, part) => sum + part.value, 0));

    readonly legend = computed(() =>
        this.parts().map((part) => ({
            ...part,
            percent: `${(this.total() ? (part.value / this.total()) * 100 : 0).toLocaleString('vi-VN', { maximumFractionDigits: 1 })}%`,
        })),
    );

    // Tổng 0 thì vẽ vòng xám trơn để khối không trống
    readonly chartData = computed<ChartData<'doughnut'>>(() => {
        const parts: IHomePart[] = this.total() ? this.parts() : [{ label: '', value: 1, color: '--app-line' }];
        return {
            labels: parts.map((part) => part.label),
            datasets: [
                {
                    data: parts.map((part) => part.value),
                    backgroundColor: parts.map((part) => readCssVar(this._root, part.color)),
                    borderWidth: parts.length > 1 ? DONUT_GAP_WIDTH : 0,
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
            tooltip: { enabled: !!this.total(), callbacks: { label: (item) => `${item.label}: ${item.parsed.toLocaleString('vi-VN')}` } },
        },
    }));
}
