import { TagSeverity } from '@app/ui';

// Type thông báo: khớp NotificationConst.TYPE_* của BE
export const NOTIFICATION_TYPE = {
    BACKGROUND_TASK_DONE: 'BACKGROUND_TASK_DONE',
    BACKGROUND_TASK_FAILED: 'BACKGROUND_TASK_FAILED',
    ARCHIVE_DUPLICATE_PENDING: 'ARCHIVE_DUPLICATE_PENDING',
    ARCHIVE_DISPOSAL_REVIEW: 'ARCHIVE_DISPOSAL_REVIEW',
    ARCHIVE_AIP_FAILED: 'ARCHIVE_AIP_FAILED',
    HOLIDAY_GENERATED: 'HOLIDAY_GENERATED',
    INTEGRITY_CHECK_ERRORS: 'INTEGRITY_CHECK_ERRORS',
    PUBLISH_REQUEST_CREATED: 'PUBLISH_REQUEST_CREATED',
    PUBLISH_REQUEST_DECIDED: 'PUBLISH_REQUEST_DECIDED',
    SUBMISSION_REGISTRATION_SUBMITTED: 'SUBMISSION_REGISTRATION_SUBMITTED',
    SUBMISSION_REGISTRATION_RETURNED: 'SUBMISSION_REGISTRATION_RETURNED',
    SUBMISSION_REGISTRATION_AGREED: 'SUBMISSION_REGISTRATION_AGREED',
    SUBMISSION_REGISTRATION_REJECTED: 'SUBMISSION_REGISTRATION_REJECTED',
    SUBMISSION_PACKAGE_CHECKED: 'SUBMISSION_PACKAGE_CHECKED',
    SUBMISSION_READY_TO_RECEIVE: 'SUBMISSION_READY_TO_RECEIVE',
    SUBMISSION_RECEIVED: 'SUBMISSION_RECEIVED',
    SUBMISSION_SUBMITTED_FOR_APPROVAL: 'SUBMISSION_SUBMITTED_FOR_APPROVAL',
    SUBMISSION_APPROVED: 'SUBMISSION_APPROVED',
    SUBMISSION_SENT_BACK: 'SUBMISSION_SENT_BACK',
    SUBMISSION_DUE_REMINDED: 'SUBMISSION_DUE_REMINDED',
    SUBMISSION_DUE_SUMMARY: 'SUBMISSION_DUE_SUMMARY',
    SUBMISSION_REPORTED: 'SUBMISSION_REPORTED',
    DISPOSAL_LIST_SCANNED: 'DISPOSAL_LIST_SCANNED',
    TRACKING_DUE: 'TRACKING_DUE',
    TRACKING_OVERDUE: 'TRACKING_OVERDUE',
    DISPOSAL_PROPOSAL_SUBMITTED: 'DISPOSAL_PROPOSAL_SUBMITTED',
    BACKUP_NOT_PASSED: 'BACKUP_NOT_PASSED',
    BACKUP_FAILED: 'BACKUP_FAILED',
    SIGNATURE_CHECK_WARNING: 'SIGNATURE_CHECK_WARNING',
    SEARCH_QUEUE_BLOCKED: 'SEARCH_QUEUE_BLOCKED',
} as const;

// RefType của tin nhắc hạn: khớp TrackingConst.REF_TYPE_* của BE
export const TRACKING_REF_TYPE = {
    REGISTRATION: 'Registration',
    READER: 'Reader',
    REQUEST: 'UsageRequest',
} as const;

// Nhóm Type: dùng cho ô lọc Loại / tag ở trang Thông báo
export const NOTIFICATION_GROUP = {
    BACKGROUND_TASK: 'background-task',
    ARCHIVE: 'archive',
    HOLIDAY: 'holiday',
} as const;

export type NotificationGroup = (typeof NOTIFICATION_GROUP)[keyof typeof NOTIFICATION_GROUP];

export const NOTIFICATION_GROUPS: { key: NotificationGroup; label: string; types: string[] }[] = [
    {
        key: NOTIFICATION_GROUP.BACKGROUND_TASK,
        label: 'Tác vụ nền',
        types: [NOTIFICATION_TYPE.BACKGROUND_TASK_DONE, NOTIFICATION_TYPE.BACKGROUND_TASK_FAILED],
    },
    {
        key: NOTIFICATION_GROUP.ARCHIVE,
        label: 'Hồ sơ lưu trữ',
        types: [
            NOTIFICATION_TYPE.ARCHIVE_DUPLICATE_PENDING,
            NOTIFICATION_TYPE.ARCHIVE_DISPOSAL_REVIEW,
            NOTIFICATION_TYPE.ARCHIVE_AIP_FAILED,
            NOTIFICATION_TYPE.INTEGRITY_CHECK_ERRORS,
            NOTIFICATION_TYPE.PUBLISH_REQUEST_CREATED,
            NOTIFICATION_TYPE.PUBLISH_REQUEST_DECIDED,
            NOTIFICATION_TYPE.DISPOSAL_LIST_SCANNED,
            NOTIFICATION_TYPE.DISPOSAL_PROPOSAL_SUBMITTED,
            NOTIFICATION_TYPE.BACKUP_NOT_PASSED,
            NOTIFICATION_TYPE.BACKUP_FAILED,
            NOTIFICATION_TYPE.SIGNATURE_CHECK_WARNING,
            NOTIFICATION_TYPE.SEARCH_QUEUE_BLOCKED,
        ],
    },
    {
        key: NOTIFICATION_GROUP.HOLIDAY,
        label: 'Lịch nghỉ',
        types: [NOTIFICATION_TYPE.HOLIDAY_GENERATED],
    },
];

// Số tin mới nhất giữ trong store cho popover chuông
export const NOTIFICATION_LATEST_SIZE = 20;

// Badge chuông quá số này thì hiện "99+"
export const NOTIFICATION_BADGE_MAX = 99;

// Màu theo Type: lớp ô icon (token --app-*) và severity tag cột Loại cùng tông
const TONE_GREEN = { toneClass: 'bg-[var(--app-accent-soft)] text-[var(--app-accent)]', severity: 'success' } as const;
const TONE_RED = { toneClass: 'bg-[var(--app-red-soft)] text-[var(--app-red)]', severity: 'danger' } as const;
const TONE_AMBER = { toneClass: 'bg-[var(--app-amber-soft)] text-[var(--app-amber)]', severity: 'warn' } as const;
const TONE_BLUE = { toneClass: 'bg-[var(--app-blue-soft)] text-[var(--app-blue)]', severity: 'info' } as const;

export interface INotificationIcon {
    icon: string;
    toneClass: string;
    severity: TagSeverity;
}

// Icon từng Type ở popover chuông và trang Thông báo; Type lạ dùng NOTIFICATION_DEFAULT_ICON
export const NOTIFICATION_ICONS: Record<string, INotificationIcon> = {
    [NOTIFICATION_TYPE.BACKGROUND_TASK_DONE]: { icon: 'pi pi-check', ...TONE_GREEN },
    [NOTIFICATION_TYPE.BACKGROUND_TASK_FAILED]: { icon: 'pi pi-exclamation-triangle', ...TONE_RED },
    [NOTIFICATION_TYPE.ARCHIVE_DUPLICATE_PENDING]: { icon: 'pi pi-clone', ...TONE_AMBER },
    [NOTIFICATION_TYPE.ARCHIVE_DISPOSAL_REVIEW]: { icon: 'pi pi-trash', ...TONE_RED },
    [NOTIFICATION_TYPE.ARCHIVE_AIP_FAILED]: { icon: 'pi pi-exclamation-triangle', ...TONE_RED },
    [NOTIFICATION_TYPE.INTEGRITY_CHECK_ERRORS]: { icon: 'pi pi-shield', ...TONE_RED },
    [NOTIFICATION_TYPE.PUBLISH_REQUEST_CREATED]: { icon: 'pi pi-megaphone', ...TONE_AMBER },
    [NOTIFICATION_TYPE.PUBLISH_REQUEST_DECIDED]: { icon: 'pi pi-megaphone', ...TONE_GREEN },
    [NOTIFICATION_TYPE.HOLIDAY_GENERATED]: { icon: 'pi pi-calendar', ...TONE_BLUE },
    [NOTIFICATION_TYPE.DISPOSAL_LIST_SCANNED]: { icon: 'pi pi-trash', ...TONE_AMBER },
    [NOTIFICATION_TYPE.TRACKING_DUE]: { icon: 'pi pi-clock', ...TONE_AMBER },
    [NOTIFICATION_TYPE.TRACKING_OVERDUE]: { icon: 'pi pi-clock', ...TONE_RED },
    [NOTIFICATION_TYPE.DISPOSAL_PROPOSAL_SUBMITTED]: { icon: 'pi pi-trash', ...TONE_BLUE },
    [NOTIFICATION_TYPE.BACKUP_NOT_PASSED]: { icon: 'pi pi-database', ...TONE_RED },
    [NOTIFICATION_TYPE.BACKUP_FAILED]: { icon: 'pi pi-database', ...TONE_RED },
    [NOTIFICATION_TYPE.SIGNATURE_CHECK_WARNING]: { icon: 'pi pi-pen-to-square', ...TONE_AMBER },
    [NOTIFICATION_TYPE.SEARCH_QUEUE_BLOCKED]: { icon: 'pi pi-search', ...TONE_RED },
};

export const NOTIFICATION_DEFAULT_ICON: INotificationIcon = { icon: 'pi pi-bell', ...TONE_BLUE };

export function getNotificationIcon(notification: { type: string }): INotificationIcon {
    return NOTIFICATION_ICONS[notification.type] ?? NOTIFICATION_DEFAULT_ICON;
}

// Pill trạng thái đọc ở trang Thông báo
export const NOTIFICATION_READ_FILTER = {
    ALL: 'all',
    UNREAD: 'unread',
} as const;

export type NotificationReadFilter = (typeof NOTIFICATION_READ_FILTER)[keyof typeof NOTIFICATION_READ_FILTER];

// Cỡ trang mặc định của trang Thông báo
export const NOTIFICATION_PAGE_SIZE = 25;

// Đường dẫn trang Thông báo (link "Xem tất cả thông báo")
export const NOTIFICATION_PAGE_URL = '/kho/core/notification';
