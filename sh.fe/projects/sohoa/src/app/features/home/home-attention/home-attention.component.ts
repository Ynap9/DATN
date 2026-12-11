import { Component, computed, input } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { RouterLink } from '@angular/router';
import { formatNumber } from '@/shared/utils/number-format';
import { HOME_SEVERITY_LABEL, IHomeAttentionItem } from '../home.constants';

@Component({
    selector: 'app-home-attention',
    imports: [NgTemplateOutlet, RouterLink],
    templateUrl: './home-attention.component.html',
    styleUrl: './home-attention.component.scss',
})
export class HomeAttentionComponent {
    items = input.required<IHomeAttentionItem[]>();

    readonly formatNumber = formatNumber;
    readonly severityLabel = HOME_SEVERITY_LABEL;

    // Dòng số 0 ẩn; số trên tiêu đề là số dòng còn hiện
    readonly visibleItems = computed(() => this.items().filter((item) => item.count > 0));
}
