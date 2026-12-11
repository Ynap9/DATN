import { TagSeverity } from '@/shared/models/data-table.models';

// Trạng thái tác vụ nền: khớp BackgroundTaskConst.STATUS_* của BE
export const BACKGROUND_TASK_STATUS = {
    WAITING: 0,
    RUNNING: 1,
    RETRYING: 2,
    SUCCEEDED: 3,
    FAILED: 4,
} as const;

export const BACKGROUND_TASK_STATUSES: { value: number; label: string; severity: TagSeverity }[] = [
    { value: BACKGROUND_TASK_STATUS.WAITING, label: 'Đang chờ', severity: 'secondary' },
    { value: BACKGROUND_TASK_STATUS.RUNNING, label: 'Đang chạy', severity: 'info' },
    { value: BACKGROUND_TASK_STATUS.RETRYING, label: 'Đang thử lại', severity: 'warn' },
    { value: BACKGROUND_TASK_STATUS.SUCCEEDED, label: 'Xong', severity: 'success' },
    { value: BACKGROUND_TASK_STATUS.FAILED, label: 'Lỗi', severity: 'danger' },
];

// Loại tác vụ nghiệp vụ: khớp BackgroundTaskConst.KIND_* của BE (tên hiện trên màn lấy từ title BE trả)
export const BACKGROUND_TASK_KIND = {
    DEV_DELAY: 'DEV_DELAY',
} as const;

export const BACKGROUND_TASK_KINDS = [{ value: BACKGROUND_TASK_KIND.DEV_DELAY, label: 'Tác vụ kiểm thử' }];

export const BACKGROUND_TASK_URL = '/kho/core/background-task';
export const BACKGROUND_TASK_PAGE_SIZE = 20;
