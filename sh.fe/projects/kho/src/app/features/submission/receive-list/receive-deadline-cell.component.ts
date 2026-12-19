import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';

// Ô Hạn phê duyệt: đỏ khi đăng ký Đang xử lý / Đã trình đã qua hạn (TT05 Đ25.6)
@Component({
    selector: 'app-receive-deadline-cell',
    imports: [DatePipe],
    template: `
        @if (row().approvalDeadline) {
            <span class="whitespace-nowrap" [style.color]="row().isOverdue ? 'var(--app-red)' : null" [class.font-semibold]="row().isOverdue">{{ row().approvalDeadline | date: 'dd/MM/yyyy' }}</span>
        }
    `,
})
export class ReceiveDeadlineCellComponent {
    row = input.required<{ approvalDeadline?: string; isOverdue: boolean }>();
    rowIndex = input<number>(0);
    data = input<unknown>();
}
