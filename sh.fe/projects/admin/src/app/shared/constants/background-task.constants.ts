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

// Tên loại tác vụ dạng chữ; Kind chưa khai thì hiện nguyên mã
export const BACKGROUND_TASK_KIND_LABELS: Record<string, string> = {
    DEV_DELAY: 'Tác vụ kiểm thử',
};
