import { Component, input } from '@angular/core';
import { INotification } from '@/models/notification.model';

// Ô "Thông báo": tiêu đề đậm khi chưa đọc, nội dung dòng dưới
@Component({
    selector: 'app-notification-title-cell',
    template: `
        <div class="flex flex-col gap-0.5">
            <span [class]="row().isRead ? 'text-[var(--app-muted)]' : 'font-semibold text-[var(--app-ink)]'">{{ row().title }}</span>
            @if (row().body) {
                <span class="text-[13px] text-[var(--app-muted)]">{{ row().body }}</span>
            }
        </div>
    `,
})
export class NotificationTitleCellComponent {
    row = input.required<INotification>();
    // DataTable CUSTOM_COMP luôn truyền đủ { row, rowIndex, data }
    rowIndex = input<number>();
    data = input<unknown>();
}
