import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { DialogService } from 'primeng/dynamicdialog';
import { INotification } from '@/models/notification.model';
import {
    isQaSampleRejected,
    NOTIFICATION_FAILED_TYPES,
    NOTIFICATION_GROUP,
    NOTIFICATION_GROUPS,
    NOTIFICATION_TYPE,
} from '@/shared/constants/notification.constants';
import { PACKAGE_SESSION_URL } from '@/shared/constants/package-session.constants';
import { PROJECT_AI_CONFIG_URL } from '@/shared/constants/project-ai-config.constants';
import { PROJECT_URL } from '@/shared/constants/project.constants';
import { SUBMISSION_VIEW } from '@/shared/constants/submission.constants';
import { openBackgroundTaskDetail } from '@/shared/components/background-task-detail-dialog/background-task-detail-dialog.component';
import { openReturnedSubmissions } from '@/shared/components/returned-submissions-dialog/returned-submissions-dialog.component';

const DATA_TRANSFER_URL = '/sohoa/construction/data-transfer';

// Bấm một thông báo đi đâu: dùng chung cho popover chuông và trang Thông báo (đánh dấu đã đọc do nơi gọi làm)
@Injectable({ providedIn: 'root' })
export class NotificationActionService {
    private readonly _router = inject(Router);
    private readonly _dialogService = inject(DialogService);

    // Chữ của link hành động dưới nội dung tin; null = không có link
    linkLabel(notification: INotification): string | null {
        if (notification.type === NOTIFICATION_TYPE.QA_RETURNED && this.hasPair(notification)) return 'Xem văn bản';
        if (isQaSampleRejected(notification) && this.hasPair(notification)) return 'Xem văn bản sai';
        if (this.hasTaskDetail(notification)) return 'Xem chi tiết';
        if (NOTIFICATION_FAILED_TYPES.includes(notification.type) && this.hasPair(notification)) return 'Mở Nhập / Xuất';
        return null;
    }

    // Bấm link: chi tiết tác vụ cho Admin, còn lại như bấm dòng
    runLink(notification: INotification) {
        if (this.hasTaskDetail(notification)) {
            openBackgroundTaskDetail(this._dialogService, notification.backgroundTaskId!);
            return;
        }
        this.open(notification);
    }

    // Dòng có chỗ để đi tới không (QA trả lại tính popup văn bản)
    canOpen(notification: INotification) {
        return this.opensReturnedSubmissions(notification) ? this.hasPair(notification) : !!this.targetOf(notification);
    }

    // Chi tiết tác vụ chỉ cho tin lỗi có backgroundTaskId (BE chỉ gắn id ở dòng của Admin)
    hasTaskDetail(notification: INotification) {
        return !!notification.backgroundTaskId && NOTIFICATION_FAILED_TYPES.includes(notification.type);
    }

    // Bấm dòng: QA trả lại / phiếu chấm mẫu trượt mở popup văn bản, các Type khác sang màn của cặp / dự án; thiếu id thì không đi đâu
    open(notification: INotification) {
        if (this.opensReturnedSubmissions(notification)) {
            if (this.hasPair(notification)) openReturnedSubmissions(this._dialogService, notification);
            return;
        }
        const target = this.targetOf(notification);
        if (target) this._router.navigate([target.url], { queryParams: target.queryParams });
    }

    private targetOf(notification: INotification): { url: string; queryParams?: Record<string, number | string> } | null {
        const { projectId, documentTypeId } = notification;
        const group = NOTIFICATION_GROUPS.find((item) => item.types.includes(notification.type))?.key;
        switch (group) {
            case NOTIFICATION_GROUP.QA_RETURNED:
            case NOTIFICATION_GROUP.MEMBER:
            case NOTIFICATION_GROUP.STORAGE_RELEASE:
                return { url: PROJECT_URL };
            case NOTIFICATION_GROUP.IMPORT:
            case NOTIFICATION_GROUP.EXPORT:
                return this.hasPair(notification)
                    ? { url: DATA_TRANSFER_URL, queryParams: { projectId: projectId!, documentTypeId: documentTypeId! } }
                    : null;
            case NOTIFICATION_GROUP.TICKET:
                return this.hasPair(notification) ? { url: `${PROJECT_URL}/${projectId}/metadata/${documentTypeId}` } : null;
            // Phiếu chờ bốc mẫu / đạt (chỉ còn ở tin cũ): danh sách văn bản của cặp ở chế độ QA (có khối phiếu chấm mẫu)
            case NOTIFICATION_GROUP.QA_SAMPLE:
                return this.hasPair(notification)
                    ? { url: `${PROJECT_URL}/${projectId}/metadata/${documentTypeId}`, queryParams: { view: SUBMISSION_VIEW.QA } }
                    : null;
            case NOTIFICATION_GROUP.DEADLINE:
            case NOTIFICATION_GROUP.ACCEPTANCE:
                return projectId ? { url: `${PROJECT_URL}/${projectId}` } : null;
            // Tin OCR cả dự án không có loại tài liệu: mở Cấu hình OCR của dự án, ô chọn tự lấy loại đầu tiên
            case NOTIFICATION_GROUP.AI_OCR:
                return projectId ? { url: PROJECT_AI_CONFIG_URL, queryParams: { projectId } } : null;
            // Tin đóng gói không gắn dự án: mở màn Kiểm tra & đóng gói, màn tự khôi phục phiên đang nhớ
            case NOTIFICATION_GROUP.PACKAGING:
                return { url: PACKAGE_SESSION_URL };
            default:
                return null;
        }
    }

    private opensReturnedSubmissions(notification: INotification) {
        return notification.type === NOTIFICATION_TYPE.QA_RETURNED || isQaSampleRejected(notification);
    }

    private hasPair(notification: INotification) {
        return !!notification.projectId && !!notification.documentTypeId;
    }
}
