import { inject, Injectable } from '@angular/core';
import { DialogService } from 'primeng/dynamicdialog';
import { INotification } from '@/models/notification.model';
import { openBackgroundTaskDetail } from '@/shared/components/background-task-detail-dialog/background-task-detail-dialog.component';

// Bấm một thông báo đi đâu: dùng chung cho popover chuông và trang Thông báo (đánh dấu đã đọc do nơi gọi làm)
@Injectable({ providedIn: 'root' })
export class NotificationActionService {
    private readonly _dialogService = inject(DialogService);

    // Chữ của link hành động dưới nội dung tin; null = không có link
    linkLabel(notification: INotification): string | null {
        return this.hasTaskDetail(notification) ? 'Xem chi tiết' : null;
    }

    // Tin tác vụ nền có backgroundTaskId thì xem được chi tiết (BE chỉ gắn id ở dòng của quản trị)
    hasTaskDetail(notification: INotification) {
        return !!notification.backgroundTaskId;
    }

    open(notification: INotification) {
        if (this.hasTaskDetail(notification)) openBackgroundTaskDetail(this._dialogService, notification.backgroundTaskId!);
    }
}
