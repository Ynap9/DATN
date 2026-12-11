import { TagSeverity } from '@/shared/models/data-table.models';

// Type thông báo: khớp NotificationConst.TYPE_* của BE
export const NOTIFICATION_TYPE = {
    IMPORT_STARTED: 'IMPORT_STARTED',
    IMPORT_DONE: 'IMPORT_DONE',
    IMPORT_FAILED: 'IMPORT_FAILED',
    EXPORT_DONE: 'EXPORT_DONE',
    EXPORT_FAILED: 'EXPORT_FAILED',
    QA_RETURNED: 'QA_RETURNED',
    QA_RETURNED_DAILY: 'QA_RETURNED_DAILY',
    PROJECT_DEADLINE: 'PROJECT_DEADLINE',
    TICKET_ASSIGNED: 'TICKET_ASSIGNED',
    TICKET_REVOKED: 'TICKET_REVOKED',
    TICKET_TRANSFERRED: 'TICKET_TRANSFERRED',
    ACCEPTANCE_STARTED: 'ACCEPTANCE_STARTED',
    ACCEPTANCE_REOPENED: 'ACCEPTANCE_REOPENED',
    ACCEPTANCE_DONE: 'ACCEPTANCE_DONE',
    MEMBER_ADDED: 'MEMBER_ADDED',
    MEMBER_REMOVED: 'MEMBER_REMOVED',
    AI_OCR_DONE: 'AI_OCR_DONE',
    AI_OCR_FAILED: 'AI_OCR_FAILED',
    PACKAGE_VERIFY_DONE: 'PACKAGE_VERIFY_DONE',
    PACKAGE_VERIFY_FAILED: 'PACKAGE_VERIFY_FAILED',
    PACKAGE_BUILD_DONE: 'PACKAGE_BUILD_DONE',
    PACKAGE_BUILD_FAILED: 'PACKAGE_BUILD_FAILED',
    PROJECT_STORAGE_RELEASE_DONE: 'PROJECT_STORAGE_RELEASE_DONE',
    PROJECT_STORAGE_RELEASE_FAILED: 'PROJECT_STORAGE_RELEASE_FAILED',
    QA_SAMPLE_READY: 'QA_SAMPLE_READY',
    // Phiếu chấm mẫu chốt; đạt / trượt theo isPassed của tin
    QA_SAMPLE_CONCLUDED: 'QA_SAMPLE_CONCLUDED',
} as const;

// Nhóm Type: dùng cho điều hướng khi bấm tin và ô lọc Loại / tag ở trang Thông báo
export const NOTIFICATION_GROUP = {
    IMPORT: 'import',
    EXPORT: 'export',
    QA_RETURNED: 'qa-returned',
    TICKET: 'ticket',
    DEADLINE: 'deadline',
    ACCEPTANCE: 'acceptance',
    MEMBER: 'member',
    AI_OCR: 'ai-ocr',
    PACKAGING: 'packaging',
    STORAGE_RELEASE: 'storage-release',
    QA_SAMPLE: 'qa-sample',
} as const;

export type NotificationGroup = (typeof NOTIFICATION_GROUP)[keyof typeof NOTIFICATION_GROUP];

export const NOTIFICATION_GROUPS: { key: NotificationGroup; label: string; types: string[] }[] = [
    {
        key: NOTIFICATION_GROUP.IMPORT,
        label: 'Import',
        types: [NOTIFICATION_TYPE.IMPORT_STARTED, NOTIFICATION_TYPE.IMPORT_DONE, NOTIFICATION_TYPE.IMPORT_FAILED],
    },
    { key: NOTIFICATION_GROUP.EXPORT, label: 'Xuất', types: [NOTIFICATION_TYPE.EXPORT_DONE, NOTIFICATION_TYPE.EXPORT_FAILED] },
    {
        key: NOTIFICATION_GROUP.QA_RETURNED,
        label: 'QA trả lại',
        types: [NOTIFICATION_TYPE.QA_RETURNED, NOTIFICATION_TYPE.QA_RETURNED_DAILY],
    },
    {
        key: NOTIFICATION_GROUP.TICKET,
        label: 'Phiếu',
        types: [NOTIFICATION_TYPE.TICKET_ASSIGNED, NOTIFICATION_TYPE.TICKET_REVOKED, NOTIFICATION_TYPE.TICKET_TRANSFERRED],
    },
    { key: NOTIFICATION_GROUP.DEADLINE, label: 'Hạn dự án', types: [NOTIFICATION_TYPE.PROJECT_DEADLINE] },
    {
        key: NOTIFICATION_GROUP.ACCEPTANCE,
        label: 'Nghiệm thu',
        types: [NOTIFICATION_TYPE.ACCEPTANCE_STARTED, NOTIFICATION_TYPE.ACCEPTANCE_REOPENED, NOTIFICATION_TYPE.ACCEPTANCE_DONE],
    },
    { key: NOTIFICATION_GROUP.MEMBER, label: 'Thành viên', types: [NOTIFICATION_TYPE.MEMBER_ADDED, NOTIFICATION_TYPE.MEMBER_REMOVED] },
    { key: NOTIFICATION_GROUP.AI_OCR, label: 'OCR', types: [NOTIFICATION_TYPE.AI_OCR_DONE, NOTIFICATION_TYPE.AI_OCR_FAILED] },
    {
        key: NOTIFICATION_GROUP.PACKAGING,
        label: 'Đóng gói',
        types: [
            NOTIFICATION_TYPE.PACKAGE_VERIFY_DONE,
            NOTIFICATION_TYPE.PACKAGE_VERIFY_FAILED,
            NOTIFICATION_TYPE.PACKAGE_BUILD_DONE,
            NOTIFICATION_TYPE.PACKAGE_BUILD_FAILED,
        ],
    },
    {
        key: NOTIFICATION_GROUP.STORAGE_RELEASE,
        label: 'Giải phóng kho',
        types: [NOTIFICATION_TYPE.PROJECT_STORAGE_RELEASE_DONE, NOTIFICATION_TYPE.PROJECT_STORAGE_RELEASE_FAILED],
    },
    { key: NOTIFICATION_GROUP.QA_SAMPLE, label: 'Chấm mẫu QA', types: [NOTIFICATION_TYPE.QA_SAMPLE_READY, NOTIFICATION_TYPE.QA_SAMPLE_CONCLUDED] },
];

// Tin lỗi của tác vụ nền: Admin có link xem chi tiết tác vụ; Import / Xuất không có chi tiết thì link "Mở Nhập / Xuất"
export const NOTIFICATION_FAILED_TYPES: string[] = [
    NOTIFICATION_TYPE.IMPORT_FAILED,
    NOTIFICATION_TYPE.EXPORT_FAILED,
    NOTIFICATION_TYPE.AI_OCR_FAILED,
    NOTIFICATION_TYPE.PACKAGE_VERIFY_FAILED,
    NOTIFICATION_TYPE.PACKAGE_BUILD_FAILED,
    NOTIFICATION_TYPE.PROJECT_STORAGE_RELEASE_FAILED,
];

// Tin cần làm ngay: tới qua SignalR thì hiện toast, Type khác chỉ tăng badge
export const NOTIFICATION_TOAST_TYPES: string[] = [
    NOTIFICATION_TYPE.IMPORT_STARTED,
    NOTIFICATION_TYPE.QA_RETURNED,
    NOTIFICATION_TYPE.TICKET_ASSIGNED,
];

// Số tin mới nhất giữ trong store cho popover chuông
export const NOTIFICATION_LATEST_SIZE = 20;

// Badge chuông quá số này thì hiện "99+"
export const NOTIFICATION_BADGE_MAX = 99;

// Màu theo nhóm Type: lớp ô icon (token --app-*) và severity tag cột Loại cùng tông
const TONE_GREEN = { toneClass: 'bg-[var(--app-accent-soft)] text-[var(--app-accent)]', severity: 'success' } as const;
const TONE_AMBER = { toneClass: 'bg-[var(--app-amber-soft)] text-[var(--app-amber)]', severity: 'warn' } as const;
const TONE_RED = { toneClass: 'bg-[var(--app-red-soft)] text-[var(--app-red)]', severity: 'danger' } as const;
const TONE_BLUE = { toneClass: 'bg-[var(--app-blue-soft)] text-[var(--app-blue)]', severity: 'info' } as const;

export interface INotificationIcon {
    icon: string;
    toneClass: string;
    severity: TagSeverity;
}

// Icon từng Type ở popover chuông và trang Thông báo; Type lạ dùng NOTIFICATION_DEFAULT_ICON
export const NOTIFICATION_ICONS: Record<string, INotificationIcon> = {
    [NOTIFICATION_TYPE.IMPORT_STARTED]: { icon: 'pi pi-sync', ...TONE_AMBER },
    [NOTIFICATION_TYPE.IMPORT_DONE]: { icon: 'pi pi-check', ...TONE_GREEN },
    [NOTIFICATION_TYPE.IMPORT_FAILED]: { icon: 'pi pi-exclamation-triangle', ...TONE_RED },
    [NOTIFICATION_TYPE.EXPORT_DONE]: { icon: 'pi pi-download', ...TONE_GREEN },
    [NOTIFICATION_TYPE.EXPORT_FAILED]: { icon: 'pi pi-exclamation-triangle', ...TONE_RED },
    [NOTIFICATION_TYPE.QA_RETURNED]: { icon: 'pi pi-replay', ...TONE_RED },
    [NOTIFICATION_TYPE.QA_RETURNED_DAILY]: { icon: 'pi pi-replay', ...TONE_RED },
    [NOTIFICATION_TYPE.PROJECT_DEADLINE]: { icon: 'pi pi-calendar-clock', ...TONE_BLUE },
    [NOTIFICATION_TYPE.TICKET_ASSIGNED]: { icon: 'pi pi-send', ...TONE_GREEN },
    [NOTIFICATION_TYPE.TICKET_REVOKED]: { icon: 'pi pi-undo', ...TONE_AMBER },
    [NOTIFICATION_TYPE.TICKET_TRANSFERRED]: { icon: 'pi pi-arrow-right-arrow-left', ...TONE_BLUE },
    [NOTIFICATION_TYPE.ACCEPTANCE_STARTED]: { icon: 'pi pi-verified', ...TONE_BLUE },
    [NOTIFICATION_TYPE.ACCEPTANCE_REOPENED]: { icon: 'pi pi-replay', ...TONE_AMBER },
    [NOTIFICATION_TYPE.ACCEPTANCE_DONE]: { icon: 'pi pi-verified', ...TONE_GREEN },
    [NOTIFICATION_TYPE.MEMBER_ADDED]: { icon: 'pi pi-user-plus', ...TONE_GREEN },
    [NOTIFICATION_TYPE.MEMBER_REMOVED]: { icon: 'pi pi-user-minus', ...TONE_AMBER },
    [NOTIFICATION_TYPE.AI_OCR_DONE]: { icon: 'pi pi-sparkles', ...TONE_GREEN },
    [NOTIFICATION_TYPE.AI_OCR_FAILED]: { icon: 'pi pi-exclamation-triangle', ...TONE_RED },
    [NOTIFICATION_TYPE.PACKAGE_VERIFY_DONE]: { icon: 'pi pi-box', ...TONE_GREEN },
    [NOTIFICATION_TYPE.PACKAGE_VERIFY_FAILED]: { icon: 'pi pi-exclamation-triangle', ...TONE_RED },
    [NOTIFICATION_TYPE.PACKAGE_BUILD_DONE]: { icon: 'pi pi-box', ...TONE_GREEN },
    [NOTIFICATION_TYPE.PACKAGE_BUILD_FAILED]: { icon: 'pi pi-exclamation-triangle', ...TONE_RED },
    [NOTIFICATION_TYPE.PROJECT_STORAGE_RELEASE_DONE]: { icon: 'pi pi-database', ...TONE_GREEN },
    [NOTIFICATION_TYPE.PROJECT_STORAGE_RELEASE_FAILED]: { icon: 'pi pi-exclamation-triangle', ...TONE_RED },
    [NOTIFICATION_TYPE.QA_SAMPLE_READY]: { icon: 'pi pi-check-square', ...TONE_BLUE },
    [NOTIFICATION_TYPE.QA_SAMPLE_CONCLUDED]: { icon: 'pi pi-check-circle', ...TONE_GREEN },
};

export const NOTIFICATION_DEFAULT_ICON: INotificationIcon = { icon: 'pi pi-bell', ...TONE_BLUE };

const QA_SAMPLE_REJECTED_ICON: INotificationIcon = { icon: 'pi pi-times-circle', ...TONE_RED };

// Phiếu chấm mẫu trượt: icon dựa vào isPassed của tin chứ không theo Type
export function isQaSampleRejected(notification: { type: string; isPassed: boolean | null }) {
    return notification.type === NOTIFICATION_TYPE.QA_SAMPLE_CONCLUDED && notification.isPassed === false;
}

// Icon của một tin ở popover chuông và trang Thông báo
export function getNotificationIcon(notification: { type: string; isPassed: boolean | null }): INotificationIcon {
    if (isQaSampleRejected(notification)) return QA_SAMPLE_REJECTED_ICON;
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
export const NOTIFICATION_PAGE_URL = '/admin/core/notification';
