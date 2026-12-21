import { Component, computed, input } from '@angular/core';
import { TooltipModule } from 'primeng/tooltip';
import { IDisposalListItem } from '@/models/disposal-list.model';

// Biểu tượng cảnh báo của dòng Xem xét hủy, rê chuột đọc nội dung
@Component({
    selector: 'app-disposal-warning-cell',
    imports: [TooltipModule],
    template: `
        @if (text()) {
            <i
                class="pi pi-exclamation-triangle text-[var(--app-amber)]"
                role="img"
                [attr.aria-label]="text()"
                [pTooltip]="text()"
                tooltipPosition="left"
            ></i>
        }
    `,
})
export class DisposalWarningCellComponent {
    row = input.required<IDisposalListItem>();
    rowIndex = input<number>(0);
    data = input<unknown>();

    readonly text = computed(() =>
        this.row()
            .warnings.map((warning) => warning.text)
            .join('. '),
    );
}
