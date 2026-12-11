import { BACKGROUND_TASK_STATUS } from '@/shared/constants/background-task.constants';
import { getBackgroundTaskStatus } from './background-task-status';

describe('getBackgroundTaskStatus', () => {
    it('mỗi trạng thái ra đúng nhãn và màu', () => {
        const cases = [
            [BACKGROUND_TASK_STATUS.WAITING, 'Đang chờ', 'secondary'],
            [BACKGROUND_TASK_STATUS.RUNNING, 'Đang chạy', 'info'],
            [BACKGROUND_TASK_STATUS.SUCCEEDED, 'Xong', 'success'],
            [BACKGROUND_TASK_STATUS.FAILED, 'Lỗi', 'danger'],
        ] as const;
        for (const [status, label, severity] of cases) {
            expect(getBackgroundTaskStatus({ status, attempt: 1, maxAttempts: 3 })).toEqual({ label, severity });
        }
    });

    it('Đang thử lại kèm lần thử / số lần tối đa', () => {
        expect(getBackgroundTaskStatus({ status: BACKGROUND_TASK_STATUS.RETRYING, attempt: 2, maxAttempts: 3 })).toEqual({
            label: 'Đang thử lại (2 / 3)',
            severity: 'warn',
        });
    });

    it('trạng thái lạ hiện nguyên số, màu xám', () => {
        expect(getBackgroundTaskStatus({ status: 9, attempt: 0, maxAttempts: 3 })).toEqual({ label: '9', severity: 'secondary' });
    });
});
