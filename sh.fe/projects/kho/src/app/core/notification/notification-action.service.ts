import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { DialogService } from 'primeng/dynamicdialog';
import { INotification } from '@/models/notification.model';
import { openBackgroundTaskDetail } from '@/shared/components/background-task-detail-dialog/background-task-detail-dialog.component';
import { ARCHIVE_DOSSIER_URL, archiveDuplicateUrl } from '@/shared/constants/archive.constants';
import { NOTIFICATION_TYPE } from '@/shared/constants/notification.constants';

// Bấm một thông báo đi đâu: dùng chung cho popover chuông và trang Thông báo (đánh dấu đã đọc do nơi gọi làm)
@Injectable({ providedIn: 'root' })
export class NotificationActionService {
    private readonly _dialogService = inject(DialogService);
    private readonly _router = inject(Router);

    // Chữ của link hành động dưới nội dung tin; null = không có link
    linkLabel(notification: INotification): string | null {
        if (this.dossierUrl(notification)) return notification.type === NOTIFICATION_TYPE.ARCHIVE_DUPLICATE_PENDING ? 'Xử lý trùng' : 'Xem hồ sơ';
        return this.hasTaskDetail(notification) ? 'Xem chi tiết' : null;
    }

    // Tin tác vụ nền có backgroundTaskId thì xem được chi tiết (BE chỉ gắn id ở dòng của quản trị)
    hasTaskDetail(notification: INotification) {
        return !!notification.backgroundTaskId;
    }

    open(notification: INotification) {
        const url = this.dossierUrl(notification);
        if (url) this._router.navigateByUrl(url);
        else if (this.hasTaskDetail(notification)) openBackgroundTaskDetail(this._dialogService, notification.backgroundTaskId!);
    }

    // Tin hồ sơ lưu trữ: chờ xử lý trùng → màn so trùng; Xem xét hủy / dựng AIP lỗi → chi tiết hồ sơ
    private dossierUrl(notification: INotification): string | null {
        const dossierId = Number(notification.refId);
        if (!dossierId) return null;
        switch (notification.type) {
            case NOTIFICATION_TYPE.ARCHIVE_DUPLICATE_PENDING:
                return archiveDuplicateUrl(dossierId);
            case NOTIFICATION_TYPE.ARCHIVE_DISPOSAL_REVIEW:
            case NOTIFICATION_TYPE.ARCHIVE_AIP_FAILED:
                return `${ARCHIVE_DOSSIER_URL}/${dossierId}`;
            default:
                return null;
        }
    }
}
