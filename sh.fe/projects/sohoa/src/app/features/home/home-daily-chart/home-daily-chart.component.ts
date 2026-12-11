import { DOCUMENT, formatDate } from '@angular/common';
import { Component, computed, inject, input, LOCALE_ID } from '@angular/core';
import { ChartData, ChartOptions } from 'chart.js';
import { ChartModule } from 'primeng/chart';
import { readCssVar } from '@/shared/utils/css-var';
import { formatCompact, formatNumber } from '@/shared/utils/number-format';
import { IHomeChartSeries } from '../home.constants';

const WEEK_DAYS = 7;
const MAX_X_TICKS = 8;
const MAX_BAR_THICKNESS = 24;

@Component({
    selector: 'app-home-daily-chart',
    imports: [ChartModule],
    templateUrl: './home-daily-chart.component.html',
    styleUrl: './home-daily-chart.component.scss',
})
export class HomeDailyChartComponent {
    private readonly _locale = inject(LOCALE_ID);
    // Token --app-* khai ở :root; đọc trên phần tử của khối thì ra rỗng khi khối chưa gắn vào DOM (lần tải đầu)
    private readonly _root = inject(DOCUMENT).documentElement;

    // Ngày yyyy-MM-dd theo thứ tự tăng dần, cùng độ dài với data của từng dãy
    dates = input.required<string[]>();
    series = input.required<IHomeChartSeries[]>();
    groupWeekly = input(false);
    // Các dãy cột chồng lên nhau trong cùng một cột
    stacked = input(false);
    ariaLabel = input.required<string>();
    // Chiều cao vùng vẽ; '100%' thì lấp theo khối cha, cha phải có chiều cao xác định
    height = input('236px');
    // Trục Y ghi số gọn (900k, 1,2tr) cho số lớn; tooltip vẫn ghi đủ
    compactAxis = input(false);

    // Gộp tuần tính lùi từ ngày cuối: mỗi nhóm 7 ngày (nhóm đầu có thể ít hơn), nhãn là ngày cuối nhóm
    private readonly _points = computed(() => {
        const dates = this.dates();
        const series = this.series();
        if (!this.groupWeekly()) {
            return { dates, values: series.map((item) => item.data) };
        }
        const groupDates: string[] = [];
        const groupValues = series.map((): number[] => []);
        for (let end = dates.length; end > 0; end -= WEEK_DAYS) {
            const start = Math.max(0, end - WEEK_DAYS);
            groupDates.unshift(dates[end - 1]);
            series.forEach((item, index) => groupValues[index].unshift(item.data.slice(start, end).reduce((sum, value) => sum + value, 0)));
        }
        return { dates: groupDates, values: groupValues };
    });

    readonly chartData = computed<ChartData<'bar' | 'line'>>(() => {
        const points = this._points();
        return {
            labels: points.dates.map((date) => formatDate(date, 'dd/MM', this._locale)),
            datasets: this.series().map((item, index) => {
                const color = readCssVar(this._root, item.color);
                return item.type === 'bar'
                    ? {
                          type: 'bar' as const,
                          label: item.label,
                          data: points.values[index],
                          backgroundColor: color,
                          borderRadius: 3,
                          maxBarThickness: MAX_BAR_THICKNESS,
                          order: 2,
                      }
                    : {
                          type: 'line' as const,
                          label: item.label,
                          data: points.values[index],
                          borderColor: color,
                          backgroundColor: color,
                          order: 1,
                      };
            }),
        };
    });

    // Tooltip theo cột (mode index), trục Y từ 0 số nguyên; chú thích vẽ ở đầu khối
    readonly chartOptions = computed<ChartOptions<'bar' | 'line'>>(() => {
        const dates = this._points().dates;
        const prefix = this.groupWeekly() ? 'Tuần đến ' : '';
        const muted = readCssVar(this._root, '--app-muted');
        const line = readCssVar(this._root, '--app-line');
        const compactAxis = this.compactAxis();
        return {
            maintainAspectRatio: false,
            interaction: { mode: 'index', intersect: false },
            elements: { line: { borderWidth: 2, cubicInterpolationMode: 'monotone' }, point: { radius: 0, hoverRadius: 4 } },
            plugins: {
                legend: { display: false },
                tooltip: {
                    callbacks: {
                        title: (items) => `${prefix}${formatDate(dates[items[0].dataIndex], 'dd/MM', this._locale)}`,
                        label: (item) => `${item.dataset.label}: ${formatNumber(item.parsed.y ?? 0)}`,
                    },
                },
            },
            scales: {
                x: { stacked: this.stacked(), grid: { display: false }, ticks: { color: muted, maxTicksLimit: MAX_X_TICKS, maxRotation: 0 } },
                y: { stacked: this.stacked(), beginAtZero: true, grid: { color: line }, border: { display: false }, ticks: { color: muted, precision: 0, ...(compactAxis ? { callback: (value) => formatCompact(Number(value)) } : {}) } },
            },
        };
    });
}
