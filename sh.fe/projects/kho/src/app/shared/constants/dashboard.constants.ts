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
