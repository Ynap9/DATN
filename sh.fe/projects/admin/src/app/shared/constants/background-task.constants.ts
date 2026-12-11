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
    SUBMISSION_IMPORT: 'SUBMISSION_IMPORT',
    SUBMISSION_EXPORT_EXCEL: 'SUBMISSION_EXPORT_EXCEL',
    SUBMISSION_EXPORT_SHEET: 'SUBMISSION_EXPORT_SHEET',
    AI_OCR_PROJECT: 'AI_OCR_PROJECT',
    PACKAGE_VERIFY: 'PACKAGE_VERIFY',
    PACKAGE_BUILD: 'PACKAGE_BUILD',
    PROJECT_STORAGE_RELEASE: 'PROJECT_STORAGE_RELEASE',
} as const;

export const BACKGROUND_TASK_KINDS = [
    { value: BACKGROUND_TASK_KIND.SUBMISSION_IMPORT, label: 'Import' },
    { value: BACKGROUND_TASK_KIND.SUBMISSION_EXPORT_EXCEL, label: 'Xuất Excel' },
    { value: BACKGROUND_TASK_KIND.SUBMISSION_EXPORT_SHEET, label: 'Xuất Google Sheet' },
    { value: BACKGROUND_TASK_KIND.AI_OCR_PROJECT, label: 'OCR cả dự án' },
    { value: BACKGROUND_TASK_KIND.PACKAGE_VERIFY, label: 'Kiểm phiên đóng gói' },
    { value: BACKGROUND_TASK_KIND.PACKAGE_BUILD, label: 'Dựng gói TT05' },
    { value: BACKGROUND_TASK_KIND.PROJECT_STORAGE_RELEASE, label: 'Giải phóng kho' },
];

export const BACKGROUND_TASK_URL = '/admin/core/background-task';
export const BACKGROUND_TASK_PAGE_SIZE = 20;
