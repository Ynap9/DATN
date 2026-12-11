import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatNumber, toPercent } from '@/shared/utils/number-format';
import { IHomeTicketItem } from '../home.constants';

// Danh sách phiếu / đợt QA: tên cặp, thanh done / total, nút Mở danh sách văn bản của cặp
@Component({
    selector: 'app-home-tickets',
    imports: [RouterLink],
    templateUrl: './home-tickets.component.html',
    styleUrl: './home-tickets.component.scss',
})
export class HomeTicketsComponent {
    title = input.required<string>();
    items = input.required<IHomeTicketItem[]>();
    emptyText = input.required<string>();

    readonly formatNumber = formatNumber;

    readonly rows = computed(() => this.items().map((item) => ({ ...item, width: toPercent(item.done, item.total) })));
}
