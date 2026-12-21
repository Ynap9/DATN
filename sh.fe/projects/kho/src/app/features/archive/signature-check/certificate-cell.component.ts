import { Component, input } from '@angular/core';
import { TooltipModule } from 'primeng/tooltip';

export interface ICertificateCell {
    text: string;
    tooltip?: string;
    class?: string;
}

// Ô số hiệu / hạn chứng thư: chữ rút gọn hoặc tô màu, rê chuột thấy đủ
@Component({
    selector: 'app-certificate-cell',
    imports: [TooltipModule],
    template: `<span [class]="data().class ?? ''" [pTooltip]="data().tooltip ?? ''" tooltipPosition="top">{{ data().text || '—' }}</span>`,
})
export class CertificateCellComponent {
    row = input<unknown>();
    rowIndex = input<number>(0);
    data = input.required<ICertificateCell>();
}
