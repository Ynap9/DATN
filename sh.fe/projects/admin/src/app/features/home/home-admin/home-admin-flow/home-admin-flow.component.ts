import { DOCUMENT, DatePipe, formatDate } from '@angular/common';
import { Component, computed, inject, input, LOCALE_ID, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ChartData, ChartOptions } from 'chart.js';
import { ChartModule } from 'primeng/chart';
import { SelectButtonModule } from 'primeng/selectbutton';
import { IGetListDashboardDay } from '@/models/dashboard.model';
import { readCssVar } from '@/shared/utils/css-var';
import { formatNumber } from '@/shared/utils/number-format';
import { HOME_FLOW_MODE, HOME_FLOW_MODE_OPTIONS, HomeFlowMode, IHomeChartSeries } from '../../home.constants';
import { HomeDailyChartComponent } from '../../home-daily-chart/home-daily-chart.component';

const CHECKED_COLOR = '--app-accent';
const QA_PASSED_COLOR = '--app-blue';
const TOTAL_COLOR = '--app-line-strong';
// Nét đứt dự báo vẽ thêm tối đa 60% độ dài kỳ
const FORECAST_MAX_RATIO = 0.6;
const MAX_X_TICKS = 8;

@Component({
    selector: 'app-home-admin-flow',
    imports: [DatePipe, FormsModule, ChartModule, SelectButtonModule, HomeDailyChartComponent],
    templateUrl: './home-admin-flow.component.html',
    styleUrl: './home-admin-flow.component.scss',
})
export class HomeAdminFlowComponent {
    private readonly _locale = inject(LOCALE_ID);
    // Token --app-* khai ở :root; đọc trên phần tử của khối thì ra rỗng khi khối chưa gắn vào DOM (lần tải đầu)
    private readonly _root = inject(DOCUMENT).documentElement;

    days = input.required<IGetListDashboardDay[]>();
    total = input.required<number>();
    etaDays = input.required<number | null>();
    groupWeekly = input.required<boolean>();

    readonly modeOptions = HOME_FLOW_MODE_OPTIONS;
    readonly flowMode = HOME_FLOW_MODE;
    readonly checkedColor = CHECKED_COLOR;
    readonly qaPassedColor = QA_PASSED_COLOR;
    readonly totalColor = TOTAL_COLOR;
    readonly formatNumber = formatNumber;
    readonly mode = signal<HomeFlowMode>(HOME_FLOW_MODE.CUMULATIVE);

    readonly dates = computed(() => this.days().map((day) => day.date));

    readonly outputSeries = computed<IHomeChartSeries[]>(() => [
        { label: 'Đã kiểm', data: this.days().map((day) => day.checkedCount), color: CHECKED_COLOR, type: 'bar' },
        { label: 'QA đạt', data: this.days().map((day) => day.qaPassedCount), color: QA_PASSED_COLOR, type: 'line' },
    ]);

    // Ngày kiểm xong dự kiến = ngày cuối kỳ + etaDays
    readonly etaDate = computed(() => {
        const etaDays = this.etaDays();
        const lastDate = this.dates().at(-1);
        return etaDays !== null && lastDate ? this.addDays(lastDate, etaDays) : null;
    });

    // Dự báo từ ngày cuối theo đường thẳng tới tổng khối lượng sau etaDays ngày, chỉ vẽ tối đa 60% độ dài kỳ
    private readonly _forecast = computed(() => {
        const etaDays = this.etaDays();
        const lastDate = this.dates().at(-1);
        if (etaDays === null || !lastDate) {
            return [];
        }
        const lastChecked = this.days().at(-1)!.cumulativeChecked ?? 0;
        const perDay = (this.total() - lastChecked) / etaDays;
        const aheadDays = Math.min(etaDays, Math.round(this.days().length * FORECAST_MAX_RATIO));
        return Array.from({ length: aheadDays }, (_, index) => ({
            date: this.addDays(lastDate, index + 1),
            value: Math.min(this.total(), Math.round(lastChecked + perDay * (index + 1))),
        }));
    });

    readonly cumulativeData = computed<ChartData<'line'>>(() => {
        const days = this.days();
        const forecast = this._forecast();
        const labels = [...days.map((day) => day.date), ...forecast.map((point) => point.date)];
        const padding = forecast.map(() => null);
        const checked = readCssVar(this._root, CHECKED_COLOR);
        return {
            labels: labels.map((date) => formatDate(date, 'dd/MM', this._locale)),
            datasets: [
                {
                    label: 'Đã kiểm',
                    data: [...days.map((day) => day.cumulativeChecked), ...padding],
                    borderColor: checked,
                    backgroundColor: checked,
                },
                {
                    label: 'QA đạt',
                    data: [...days.map((day) => day.cumulativeQaPassed), ...padding],
                    borderColor: readCssVar(this._root, QA_PASSED_COLOR),
                    backgroundColor: readCssVar(this._root, QA_PASSED_COLOR),
                },
                ...(forecast.length
                    ? [
                          {
                              label: 'Dự báo',
                              data: [
                                  ...days.slice(0, -1).map(() => null),
                                  days.at(-1)!.cumulativeChecked,
                                  ...forecast.map((point) => point.value),
                              ],
                              borderColor: checked,
                              backgroundColor: checked,
                              borderDash: [6, 4],
                          },
                      ]
                    : []),
                {
                    label: 'Tổng khối lượng',
                    data: labels.map(() => this.total()),
                    borderColor: readCssVar(this._root, TOTAL_COLOR),
                    backgroundColor: readCssVar(this._root, TOTAL_COLOR),
                    borderDash: [3, 3],
                    borderWidth: 1,
                },
            ],
        };
    });

    // Tooltip theo ngày (mode index), bỏ dòng không có số; trục Y từ 0 số nguyên
    readonly cumulativeOptions = computed<ChartOptions<'line'>>(() => {
        const muted = readCssVar(this._root, '--app-muted');
        const line = readCssVar(this._root, '--app-line');
        return {
            maintainAspectRatio: false,
            interaction: { mode: 'index', intersect: false },
            elements: { line: { borderWidth: 2, cubicInterpolationMode: 'monotone' }, point: { radius: 0, hoverRadius: 4 } },
            plugins: {
                legend: { display: false },
                tooltip: {
                    filter: (item) => item.parsed.y !== null,
                    callbacks: { label: (item) => `${item.dataset.label}: ${formatNumber(item.parsed.y ?? 0)}` },
                },
            },
            scales: {
                x: { grid: { display: false }, ticks: { color: muted, maxTicksLimit: MAX_X_TICKS, maxRotation: 0 } },
                y: { beginAtZero: true, grid: { color: line }, border: { display: false }, ticks: { color: muted, precision: 0 } },
            },
        };
    });

    // Cộng ngày theo lịch địa phương, trả yyyy-MM-dd
    private addDays(date: string, days: number) {
        const base = new Date(date);
        return formatDate(new Date(base.getFullYear(), base.getMonth(), base.getDate() + days), 'yyyy-MM-dd', 'en-US');
    }
}
