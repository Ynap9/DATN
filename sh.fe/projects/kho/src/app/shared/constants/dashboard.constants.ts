// Kỳ mặc định 30 ngày tính cả hôm nay, khớp DashboardConst.DEFAULT_PERIOD_DAYS của BE
export const DASHBOARD_PERIOD_DAYS = 30;

// Loại việc cần chú ý, khớp DashboardConst.ATTENTION_* của BE
export const DASHBOARD_ATTENTION = {
    REGISTRATION_OVERDUE: 1,
    APPROVAL_OVERDUE: 2,
    REQUEST_OVERDUE: 3,
    BACKUP_NOT_PASSED: 4,
    INTEGRITY_PENDING: 5,
    SIGNATURE_REVOKED: 6,
    SIGNATURE_EXPIRING: 7,
    PROCESSING_OVERDUE: 8,
    SIGNATURE_INVALID: 9,
    SIGNATURE_EXPIRED: 10,
} as const;

export const DASHBOARD_CHART_MODE = {
    RECEIVED: 'received',
    REQUEST: 'request',
} as const;

export type DashboardChartMode = (typeof DASHBOARD_CHART_MODE)[keyof typeof DASHBOARD_CHART_MODE];

export const DASHBOARD_CHART_MODE_OPTIONS: { value: DashboardChartMode; label: string }[] = [
    { value: DASHBOARD_CHART_MODE.RECEIVED, label: 'Hồ sơ vào kho' },
    { value: DASHBOARD_CHART_MODE.REQUEST, label: 'Phiếu yêu cầu' },
];

// Số ngày gộp một cột theo độ dài kỳ, để cột không quá nhỏ
export const DASHBOARD_CHART_GROUPS = [
    { maxDays: 62, groupDays: 1 },
    { maxDays: 400, groupDays: 7 },
    { maxDays: Infinity, groupDays: 30 },
];

// Màu theo loại phiếu Đọc / Sao chép / Cung cấp thông tin, theo thứ tự BE trả
export const DASHBOARD_REQUEST_COLORS = ['--app-accent', '--app-amber', '--app-blue'];

// Màu theo mức công bố 1 Ẩn, 2 Mục lục, 3 Toàn văn
export const DASHBOARD_PUBLISH_COLORS: Record<number, string> = { 1: '--app-line-strong', 2: '--app-amber', 3: '--app-accent' };

export const DASHBOARD_TOP_DOCUMENT_TYPES = 5;
