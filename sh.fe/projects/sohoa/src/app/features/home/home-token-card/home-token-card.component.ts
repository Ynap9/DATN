import { Component, computed, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SelectButtonModule } from 'primeng/selectbutton';
import { IViewDashboardAiTokens } from '@/models/dashboard.model';
import { formatNumber } from '@/shared/utils/number-format';
import { HomeDailyChartComponent } from '../home-daily-chart/home-daily-chart.component';
import { HOME_TOKEN_PART, HOME_TOKEN_TAB, HOME_TOKEN_TAB_OPTIONS, HomeTokenTab, IHomeChartSeries } from '../home.constants';

interface ITokenModelRow {
    id: number;
    name: string;
    provider: string | null;
    total: number;
    calls: number;
    // Độ dài hai đoạn vào / ra theo % của model nhiều token nhất
    inputWidth: number;
    outputWidth: number;
}

// Khối token gọi API AI của trang chủ Admin: theo ngày (cột chồng vào / ra) hoặc theo mô hình; kỳ không có lượt gọi thì để trống
@Component({
    selector: 'app-home-token-card',
    imports: [FormsModule, SelectButtonModule, HomeDailyChartComponent],
    templateUrl: './home-token-card.component.html',
    styleUrl: './home-token-card.component.scss',
})
export class HomeTokenCardComponent {
    data = input.required<IViewDashboardAiTokens>();
    groupWeekly = input(false);

    readonly tabOptions = HOME_TOKEN_TAB_OPTIONS;
    readonly tabs = HOME_TOKEN_TAB;
    readonly part = HOME_TOKEN_PART;
    readonly formatNumber = formatNumber;
    readonly tab = signal<HomeTokenTab>(HOME_TOKEN_TAB.BY_DAY);

    readonly isEmpty = computed(() => this.data().totalTokens === 0);
    readonly dates = computed(() => this.data().days.map((day) => day.date));
    readonly series = computed<IHomeChartSeries[]>(() => [
        { label: HOME_TOKEN_PART.INPUT.label, data: this.data().days.map((day) => day.inputTokens), color: HOME_TOKEN_PART.INPUT.color, type: 'bar' },
        { label: HOME_TOKEN_PART.OUTPUT.label, data: this.data().days.map((day) => day.outputTokens), color: HOME_TOKEN_PART.OUTPUT.color, type: 'bar' },
    ]);

    // Sắp theo tổng token giảm dần; thanh dài nhất là model nhiều token nhất
    readonly modelRows = computed<ITokenModelRow[]>(() => {
        const models = [...this.data().models].sort((a, b) => b.inputTokens + b.outputTokens - (a.inputTokens + a.outputTokens));
        const max = models.length ? models[0].inputTokens + models[0].outputTokens : 0;
        return models.map((model) => ({
            id: model.aiModelId,
            name: model.modelName,
            provider: model.providerName,
            total: model.inputTokens + model.outputTokens,
            calls: model.calls,
            inputWidth: max ? (model.inputTokens / max) * 100 : 0,
            outputWidth: max ? (model.outputTokens / max) * 100 : 0,
        }));
    });
}
