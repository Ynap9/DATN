import { BadgeTone } from '@app/ui';

// Trạng thái đợt kiểm: khớp IntegrityCheckConst.STATUS_* của BE
export const INTEGRITY_RUN_STATUS = {
    RUNNING: 1,
    DONE: 2,
    FAILED: 3,
} as const;

export const INTEGRITY_RUN_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: INTEGRITY_RUN_STATUS.RUNNING, label: 'Đang kiểm', tone: 'amber' },
    { value: INTEGRITY_RUN_STATUS.DONE, label: 'Hoàn thành', tone: 'green' },
    { value: INTEGRITY_RUN_STATUS.FAILED, label: 'Lỗi', tone: 'red' },
];

// Loại lỗi: khớp IntegrityCheckConst.KIND_* của BE
export const INTEGRITY_ERROR_KINDS: { value: number; label: string; tone: BadgeTone }[] = [
    { value: 1, label: 'Mất tệp', tone: 'red' },
    { value: 2, label: 'Sai mã băm', tone: 'red' },
    { value: 3, label: 'Thiếu gói AIP', tone: 'amber' },
    { value: 4, label: 'Dữ liệu chủ', tone: 'amber' },
];

// Trạng thái xử lý lỗi: khớp IntegrityCheckConst.FIX_* của BE
export const INTEGRITY_FIX_STATUS = {
    PENDING: 1,
    DONE: 2,
} as const;

export const INTEGRITY_FIX_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: INTEGRITY_FIX_STATUS.PENDING, label: 'Chưa xử lý', tone: 'gray' },
    { value: INTEGRITY_FIX_STATUS.DONE, label: 'Đã khắc phục', tone: 'green' },
];

// Năm chọn ở tab Kế hoạch: từ năm nay lùi / tiến ngần này năm
export const INTEGRITY_PLAN_YEAR_RANGE = 5;

export const INTEGRITY_MAX_LENGTH = {
    NOTE: 2000,
    DEVICE: 500,
    PROPOSAL: 4000,
    FIX_NOTE: 2000,
} as const;
