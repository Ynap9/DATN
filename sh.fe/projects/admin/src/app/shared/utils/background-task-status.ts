import { IBackgroundTask } from '@/models/background-task.model';
import { BACKGROUND_TASK_STATUS, BACKGROUND_TASK_STATUSES } from '@/shared/constants/background-task.constants';
import { TagSeverity } from '@/shared/models/data-table.models';

// Nhãn + màu trạng thái tác vụ nền; Đang thử lại kèm lần thử "(n / m)"; trạng thái lạ hiện nguyên số
export function getBackgroundTaskStatus(task: Pick<IBackgroundTask, 'status' | 'attempt' | 'maxAttempts'>): { label: string; severity: TagSeverity } {
    const status = BACKGROUND_TASK_STATUSES.find((item) => item.value === task.status);
    if (!status) return { label: String(task.status), severity: 'secondary' };
    const label = task.status === BACKGROUND_TASK_STATUS.RETRYING ? `${status.label} (${task.attempt} / ${task.maxAttempts})` : status.label;
    return { label, severity: status.severity };
}
