import { DOCUMENT } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { ChartData, ChartOptions } from 'chart.js';
import { ChartModule } from 'primeng/chart';
import { IHomeChart } from '@/models/dashboard.model';
import { readCssVar } from '@/shared/utils/css-var';

const MAX_X_TICKS = 8;
const MAX_BAR_THICKNESS = 24;

// Biểu đồ cột chồng theo ngày; khối cha phải có chiều cao xác định
@Component({
    selector: 'app-home-daily-chart',
    imports: [ChartModule],
    templateUrl: './home-daily-chart.component.html',
    styleUrl: './home-daily-chart.component.scss',
})
export class HomeDailyChartComponent {
    // Token --app-* khai ở :root; đọc trên phần tử của khối thì ra rỗng khi khối chưa gắn vào DOM (lần tải đầu)
    private readonly _root = inject(DOCUMENT).documentElement;

    chart = input.required<IHomeChart>();
    ariaLabel = input.required<string>();

    readonly chartData = computed<ChartData<'bar'>>(() => ({
        labels: this.chart().labels,
        datasets: this.chart().series.map((item) => ({
            label: item.label,
            data: item.data,
            backgroundColor: readCssVar(this._root, item.color),
            borderRadius: 3,
            maxBarThickness: MAX_BAR_THICKNESS,
        })),
    }));

    readonly chartOptions = computed<ChartOptions<'bar'>>(() => {
        const titles = this.chart().titles;
        const muted = readCssVar(this._root, '--app-muted');
        return {
            maintainAspectRatio: false,
            interaction: { mode: 'index', intersect: false },
            plugins: {
                legend: { display: false },
                tooltip: {
                    callbacks: {
                        title: (items) => titles[items[0].dataIndex],
                        label: (item) => `${item.dataset.label}: ${(item.parsed.y ?? 0).toLocaleString('vi-VN')}`,
                    },
                },
            },
            scales: {
                x: { stacked: true, grid: { display: false }, ticks: { color: muted, maxTicksLimit: MAX_X_TICKS, maxRotation: 0 } },
                y: {
                    stacked: true,
                    beginAtZero: true,
                    grid: { color: readCssVar(this._root, '--app-line') },
                    border: { display: false },
                    ticks: { color: muted, precision: 0, callback: (value) => Number(value).toLocaleString('vi-VN') },
                },
            },
        };
    });
}
