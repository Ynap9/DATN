import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { DialogService } from 'primeng/dynamicdialog';
import { INotification } from '@/models/notification.model';
import { openBackgroundTaskDetail } from '@/shared/components/background-task-detail-dialog/background-task-detail-dialog.component';
import { ARCHIVE_DOSSIER_URL, archiveDuplicateUrl, archiveIntegrityRunUrl } from '@/shared/constants/archive.constants';
import { ARCHIVE_SIGNATURE_CHECK_URL } from '@/shared/constants/archive-signature-check.constants';
import { SEARCH_INDEX_URL } from '@/shared/constants/search-index.constants';
import { backupRunUrl } from '@/shared/constants/backup.constants';
import { DISPOSAL_LIST_URL, disposalProposalUrl } from '@/shared/constants/disposal.constants';
import { NOTIFICATION_TYPE, TRACKING_REF_TYPE } from '@/shared/constants/notification.constants';
import { APPROVAL_URL, RECEIVE_URL, REGISTRATION_URL, SUBMISSION_DUE_URL, SUBMISSION_REPORT_URL } from '@/shared/constants/submission.constants';
import { USAGE_PUBLISH_URL, USAGE_READER_URL, USAGE_REQUEST_URL } from '@/shared/constants/usage.constants';

// Tin thu nộp mở chi tiết đăng ký nộp: màn cơ quan nộp và kho đều xem được
const REGISTRATION_LINK_TYPES: readonly string[] = [
    NOTIFICATION_TYPE.SUBMISSION_REGISTRATION_SUBMITTED,
    NOTIFICATION_TYPE.SUBMISSION_REGISTRATION_RETURNED,
    NOTIFICATION_TYPE.SUBMISSION_REGISTRATION_AGREED,
    NOTIFICATION_TYPE.SUBMISSION_REGISTRATION_REJECTED,
    NOTIFICATION_TYPE.SUBMISSION_PACKAGE_CHECKED,
    NOTIFICATION_TYPE.SUBMISSION_RECEIVED,
    NOTIFICATION_TYPE.SUBMISSION_APPROVED,
];

// Bấm một thông báo đi đâu: dùng chung cho popover chuông và trang Thông báo (đánh dấu đã đọc do nơi gọi làm)
@Injectable({ providedIn: 'root' })
export class NotificationActionService {
    private readonly _dialogService = inject(DialogService);
    private readonly _router = inject(Router);

    // Chữ của link hành động dưới nội dung tin; null = không có link
    linkLabel(notification: INotification): string | null {
        if (this.refUrl(notification)) {
            if (notification.type === NOTIFICATION_TYPE.INTEGRITY_CHECK_ERRORS) return 'Xem đợt kiểm';
            if (notification.type === NOTIFICATION_TYPE.PUBLISH_REQUEST_CREATED || notification.type === NOTIFICATION_TYPE.PUBLISH_REQUEST_DECIDED) return 'Xem đề xuất';
            if (notification.type === NOTIFICATION_TYPE.SUBMISSION_READY_TO_RECEIVE) return 'Tiếp nhận';
            if (notification.type === NOTIFICATION_TYPE.SUBMISSION_SENT_BACK) return 'Xử lý tiếp';
            if (notification.type === NOTIFICATION_TYPE.SUBMISSION_SUBMITTED_FOR_APPROVAL) return 'Phê duyệt';
            if (notification.type === NOTIFICATION_TYPE.SUBMISSION_DUE_REMINDED) return 'Đăng ký nộp';
            if (notification.type === NOTIFICATION_TYPE.SUBMISSION_DUE_SUMMARY) return 'Xem nguồn nộp';
            if (notification.type === NOTIFICATION_TYPE.SUBMISSION_REPORTED) return 'Xem hồ sơ quá trình';
            if (REGISTRATION_LINK_TYPES.includes(notification.type)) return 'Xem đăng ký';
            if (notification.type === NOTIFICATION_TYPE.DISPOSAL_LIST_SCANNED) return 'Xem danh mục';
            if (notification.type === NOTIFICATION_TYPE.DISPOSAL_PROPOSAL_SUBMITTED) return 'Thẩm định';
            if (notification.type === NOTIFICATION_TYPE.TRACKING_DUE || notification.type === NOTIFICATION_TYPE.TRACKING_OVERDUE) return 'Mở việc';
            if (notification.type === NOTIFICATION_TYPE.BACKUP_NOT_PASSED || notification.type === NOTIFICATION_TYPE.BACKUP_FAILED) return 'Xem lượt sao lưu';
            if (notification.type === NOTIFICATION_TYPE.SIGNATURE_CHECK_WARNING) return 'Xem kết quả kiểm';
            if (notification.type === NOTIFICATION_TYPE.SEARCH_QUEUE_BLOCKED) return 'Xem chỉ mục';
            return notification.type === NOTIFICATION_TYPE.ARCHIVE_DUPLICATE_PENDING ? 'Xử lý trùng' : 'Xem hồ sơ';
        }
        return this.hasTaskDetail(notification) ? 'Xem chi tiết' : null;
    }

    // Tin tác vụ nền có backgroundTaskId thì xem được chi tiết (BE chỉ gắn id ở dòng của quản trị)
    hasTaskDetail(notification: INotification) {
        return !!notification.backgroundTaskId;
    }

    open(notification: INotification) {
        const url = this.refUrl(notification);
        if (url) this._router.navigateByUrl(url);
        else if (this.hasTaskDetail(notification)) openBackgroundTaskDetail(this._dialogService, notification.backgroundTaskId!);
    }

    // Tin hồ sơ lưu trữ: chờ xử lý trùng → màn so trùng; Xem xét hủy / dựng AIP lỗi → chi tiết hồ sơ; đợt kiểm có lỗi → màn đợt kiểm;
    // đề xuất công bố → màn Công bố mở đề xuất; đủ gói chờ tiếp nhận / bị trả về xử lý tiếp → màn Tiếp nhận; trình phê duyệt → màn Phê duyệt;
    // nhắc hạn nộp → danh sách đăng ký (cơ quan) / Nguồn nộp đến hạn (tin gộp cho viên chức, không có refId); tin thu nộp khác → chi tiết đăng ký nộp;
    // quét danh mục hết giá trị (refId là năm danh mục) → danh mục năm đó; đề nghị hủy chờ thẩm định → chi tiết đề nghị; lượt sao lưu không đạt / lỗi → chi tiết lượt;
    // chữ ký cần xử lý → màn Kiểm chữ ký định kỳ; nhắc hạn chung → màn chi tiết gốc theo refType
    private refUrl(notification: INotification): string | null {
        if (notification.type === NOTIFICATION_TYPE.SUBMISSION_DUE_SUMMARY) return SUBMISSION_DUE_URL;
        if (notification.type === NOTIFICATION_TYPE.SEARCH_QUEUE_BLOCKED) return SEARCH_INDEX_URL;
        const refId = Number(notification.refId);
        if (!refId) return null;
        switch (notification.type) {
            case NOTIFICATION_TYPE.ARCHIVE_DUPLICATE_PENDING:
                return archiveDuplicateUrl(refId);
            case NOTIFICATION_TYPE.ARCHIVE_DISPOSAL_REVIEW:
            case NOTIFICATION_TYPE.ARCHIVE_AIP_FAILED:
                return `${ARCHIVE_DOSSIER_URL}/${refId}`;
            case NOTIFICATION_TYPE.INTEGRITY_CHECK_ERRORS:
                return archiveIntegrityRunUrl(refId);
            case NOTIFICATION_TYPE.PUBLISH_REQUEST_CREATED:
            case NOTIFICATION_TYPE.PUBLISH_REQUEST_DECIDED:
                return `${USAGE_PUBLISH_URL}?id=${refId}`;
            case NOTIFICATION_TYPE.SUBMISSION_READY_TO_RECEIVE:
            case NOTIFICATION_TYPE.SUBMISSION_SENT_BACK:
                return `${RECEIVE_URL}/${refId}`;
            case NOTIFICATION_TYPE.SUBMISSION_DUE_REMINDED:
                return REGISTRATION_URL;
            case NOTIFICATION_TYPE.SUBMISSION_SUBMITTED_FOR_APPROVAL:
                return `${APPROVAL_URL}/${refId}`;
            case NOTIFICATION_TYPE.SUBMISSION_REPORTED:
                return `${SUBMISSION_REPORT_URL}/${refId}`;
            case NOTIFICATION_TYPE.DISPOSAL_LIST_SCANNED:
                return `${DISPOSAL_LIST_URL}?year=${refId}`;
            case NOTIFICATION_TYPE.DISPOSAL_PROPOSAL_SUBMITTED:
                return disposalProposalUrl(refId);
            case NOTIFICATION_TYPE.TRACKING_DUE:
            case NOTIFICATION_TYPE.TRACKING_OVERDUE:
                if (notification.refType === TRACKING_REF_TYPE.READER) return `${USAGE_READER_URL}/${refId}`;
                if (notification.refType === TRACKING_REF_TYPE.REQUEST) return `${USAGE_REQUEST_URL}/${refId}`;
                return `${REGISTRATION_URL}/${refId}`;
            case NOTIFICATION_TYPE.BACKUP_NOT_PASSED:
            case NOTIFICATION_TYPE.BACKUP_FAILED:
                return backupRunUrl(refId);
            case NOTIFICATION_TYPE.SIGNATURE_CHECK_WARNING:
                return ARCHIVE_SIGNATURE_CHECK_URL;
            default:
                return REGISTRATION_LINK_TYPES.includes(notification.type) ? `${REGISTRATION_URL}/${refId}` : null;
        }
    }
}
