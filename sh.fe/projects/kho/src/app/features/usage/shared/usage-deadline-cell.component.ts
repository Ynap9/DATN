import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';

// Ô hạn của độc giả / phiếu yêu cầu: đỏ đậm khi đã quá hạn mà chưa xử lý xong
@Component({
    selector: 'app-usage-deadline-cell',
    imports: [DatePipe],
    template: `
        @if (row().deadline) {
            <span class="whitespace-nowrap" [style.color]="row().isOverdue ? 'var(--app-red)' : null" [class.font-semibold]="row().isOverdue">{{ row().deadline | date: 'dd/MM/yyyy' }}</span>
        }
    `,
})
export class UsageDeadlineCellComponent {
    row = input.required<{ deadline: string | null; isOverdue: boolean }>();
    rowIndex = input<number>(0);
    data = input<unknown>();
}
