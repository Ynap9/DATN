import { ITableBadge } from '@/shared/models/data-table.models';

// QaAssignmentConst.MODE_*
export const QA_TICKET_MODE = {
    FULL: 'FULL',
    SAMPLE: 'SAMPLE',
} as const;

// QaAssignmentConst.STATUS_*
export const QA_TICKET_STATUS = {
    WAITING: 'WAITING',
    ACTIVE: 'ACTIVE',
    REJECTED: 'REJECTED',
    PASSED: 'PASSED',
    CANCELLED: 'CANCELLED',
} as const;

// Nhãn + màu tag trạng thái phiếu chấm mẫu
export const QA_TICKET_STATUS_BADGE: Record<string, ITableBadge> = {
    [QA_TICKET_STATUS.WAITING]: { label: 'Chờ bốc mẫu', tone: 'blue' },
    [QA_TICKET_STATUS.ACTIVE]: { label: 'Đang chấm', tone: 'amber' },
    [QA_TICKET_STATUS.REJECTED]: { label: 'Trả lại, chờ rà', tone: 'red' },
    [QA_TICKET_STATUS.PASSED]: { label: 'Đạt', tone: 'green' },
    [QA_TICKET_STATUS.CANCELLED]: { label: 'Đã huỷ', tone: 'gray' },
};

// Phiếu chưa xong hiện mặc định ở khối phiếu chấm mẫu
export const QA_TICKET_OPEN_STATUSES: string[] = [QA_TICKET_STATUS.WAITING, QA_TICKET_STATUS.ACTIVE, QA_TICKET_STATUS.REJECTED];

// Mặc định cấu hình chấm mẫu (QaSamplingConfig) và khoảng cho phép
export const QA_SAMPLING_DEFAULT = { SAMPLE_PERCENT: 30, THRESHOLD_PERCENT: 50 } as const;
export const QA_SAMPLING_PERCENT_MIN = 1;
export const QA_SAMPLING_PERCENT_MAX = 100;

// n = ceil(m × % / 100) trong [1, m]; k = max(1, ceil(n × ngưỡng / 100)) — khớp BE QaTicket
export function calcSampleSize(documentCount: number, samplePercent: number) {
    return Math.min(documentCount, Math.max(1, Math.ceil((documentCount * samplePercent) / 100)));
}

export function calcFailThreshold(sampleSize: number, thresholdPercent: number) {
    return Math.max(1, Math.ceil((sampleSize * thresholdPercent) / 100));
}

// Mã lỗi chấm mẫu (BE ErrorCodes)
export const QA_SAMPLE_ERROR_CODE = {
    TICKET_NOT_FOUND: 327,
    SUBMISSION_LOCKED: 332,
    NOT_SAMPLE: 333,
    NOT_ASSIGNEE: 334,
    TICKET_STATUS_INVALID: 335,
    SAMPLING_IN_USE: 357,
    SAMPLING_DISABLED: 358,
    BY_ENTRY_USER: 359,
    HAS_QA_ACTIVITY: 360,
    NOT_READY: 361,
    TICKET_LOCKED: 362,
} as const;
