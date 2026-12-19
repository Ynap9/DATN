import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';

// Ô Hạn trả lời: đỏ khi đăng ký Chờ xác nhận đã qua hạn 7 ngày làm việc
@Component({
    selector: 'app-registration-deadline-cell',
    imports: [DatePipe],
    template: `
        @if (row().responseDeadline) {
            <span class="whitespace-nowrap" [style.color]="row().isOverdue ? 'var(--app-red)' : null" [class.font-semibold]="row().isOverdue">{{ row().responseDeadline | date: 'dd/MM/yyyy' }}</span>
        }
    `,
})
export class RegistrationDeadlineCellComponent {
    row = input.required<{ responseDeadline?: string; isOverdue: boolean }>();
    rowIndex = input<number>(0);
    data = input<unknown>();
}
