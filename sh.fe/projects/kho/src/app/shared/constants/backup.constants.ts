import { BadgeTone, ITableBadge } from '@app/ui';

export const ARCHIVE_BACKUP_URL = '/kho/archive/backup';

export function backupRunUrl(runId: number): string {
    return `${ARCHIVE_BACKUP_URL}/run/${runId}`;
}

export function backupIncidentUrl(incidentId: number): string {
    return `${ARCHIVE_BACKUP_URL}/incident/${incidentId}`;
}

// Loại lượt, nguồn chạy, trạng thái: khớp BackupConst của BE
export const BACKUP_KIND = { INCREMENTAL: 1, MONTHLY_FULL: 2, THREE_YEAR_FULL: 3 } as const;

export const BACKUP_KINDS = [
    { value: BACKUP_KIND.INCREMENTAL, label: 'Gia tăng' },
    { value: BACKUP_KIND.MONTHLY_FULL, label: 'Đầy đủ hằng tháng' },
    { value: BACKUP_KIND.THREE_YEAR_FULL, label: 'Đầy đủ 03 năm' },
];

export const BACKUP_TRIGGER_JOB = 1;

export const BACKUP_RUN_STATUS = { RUNNING: 1, PASSED: 2, NOT_PASSED: 3, ERROR: 4 } as const;

export const BACKUP_RUN_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: BACKUP_RUN_STATUS.RUNNING, label: 'Đang chạy', tone: 'blue' },
    { value: BACKUP_RUN_STATUS.PASSED, label: 'Đạt', tone: 'green' },
    { value: BACKUP_RUN_STATUS.NOT_PASSED, label: 'Không đạt', tone: 'red' },
    { value: BACKUP_RUN_STATUS.ERROR, label: 'Lỗi', tone: 'red' },
];

// Lượt Đạt quá chu kỳ giữ đã xoá tệp hiện "Đã dọn"; lượt Không đạt / Lỗi giữ nguyên kết quả để còn thấy lý do
export const BACKUP_PURGED_BADGE: ITableBadge = { label: 'Đã dọn', tone: 'gray' };

export function backupRunBadge(run: { status: number; purgedDate: string | null }): ITableBadge {
    if (run.status === BACKUP_RUN_STATUS.PASSED && run.purgedDate) return BACKUP_PURGED_BADGE;
    return BACKUP_RUN_STATUSES.find((status) => status.value === run.status)!;
}

// Ô lọc Kết quả: Đã dọn không phải trạng thái của BE, đổi sang cờ purged khi gọi API
export const BACKUP_RESULT_PURGED = 0;
export const BACKUP_RESULT_FILTERS = [...BACKUP_RUN_STATUSES, { value: BACKUP_RESULT_PURGED, label: 'Đã dọn' }];

export const BACKUP_CAUSES = [
    { value: 1, label: 'Phần cứng' },
    { value: 2, label: 'Phần mềm' },
    { value: 3, label: 'Khác' },
];

export const BACKUP_INCIDENT_STATUS = { NEW: 1, RESTORING: 2, RESTORED: 3, ERROR: 4 } as const;

export const BACKUP_INCIDENT_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: BACKUP_INCIDENT_STATUS.NEW, label: 'Mới ghi', tone: 'gray' },
    { value: BACKUP_INCIDENT_STATUS.RESTORING, label: 'Đang phục hồi', tone: 'amber' },
    { value: BACKUP_INCIDENT_STATUS.RESTORED, label: 'Đã phục hồi', tone: 'green' },
    { value: BACKUP_INCIDENT_STATUS.ERROR, label: 'Lỗi', tone: 'red' },
];

export const BACKUP_FILE_RESULT = { PENDING: 0, OK: 1 } as const;

export const BACKUP_MAX_LENGTH = { SHORT_TEXT: 500, TEXT: 4000 } as const;
export const BACKUP_PAGE_SIZE = 20;
// Lượt / phục hồi đang chạy: hỏi lại định kỳ vì lượt của job không có tác vụ nền để nghe SignalR
export const BACKUP_POLL_MS = 3000;
export const BACKUP_QUARTERS = [1, 2, 3, 4].map((value) => ({ value, label: `Quý ${value}` }));
