import { TagSeverity } from '@app/ui';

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
    SIGNING_BATCH_ZIP: 'SIGNING_BATCH_ZIP',
    PACKAGE_VERIFY: 'PACKAGE_VERIFY',
    PACKAGE_BUILD: 'PACKAGE_BUILD',
    ARCHIVE_IMPORT: 'ARCHIVE_IMPORT',
    ARCHIVE_AIP_BUILD: 'ARCHIVE_AIP_BUILD',
    INTEGRITY_CHECK: 'INTEGRITY_CHECK',
    SIGNATURE_CHECK: 'SIGNATURE_CHECK',
    BACKUP_RUN: 'BACKUP_RUN',
    BACKUP_RESTORE: 'BACKUP_RESTORE',
    DISPOSAL_EXECUTE: 'DISPOSAL_EXECUTE',
    SEARCH_REBUILD: 'SEARCH_REBUILD',
} as const;

export const BACKGROUND_TASK_KINDS = [
    { value: BACKGROUND_TASK_KIND.DEV_DELAY, label: 'Tác vụ kiểm thử' },
    { value: BACKGROUND_TASK_KIND.SIGNING_BATCH_ZIP, label: 'Nén file đã ký' },
    { value: BACKGROUND_TASK_KIND.PACKAGE_VERIFY, label: 'Kiểm phiên đóng gói' },
    { value: BACKGROUND_TASK_KIND.PACKAGE_BUILD, label: 'Dựng gói TT05' },
    { value: BACKGROUND_TASK_KIND.ARCHIVE_IMPORT, label: 'Nạp gói vào kho' },
    { value: BACKGROUND_TASK_KIND.ARCHIVE_AIP_BUILD, label: 'Cập nhật gói AIP' },
    { value: BACKGROUND_TASK_KIND.INTEGRITY_CHECK, label: 'Kiểm tra tài liệu lưu trữ số' },
    { value: BACKGROUND_TASK_KIND.SIGNATURE_CHECK, label: 'Kiểm chữ ký số' },
    { value: BACKGROUND_TASK_KIND.BACKUP_RUN, label: 'Sao lưu dữ liệu' },
    { value: BACKGROUND_TASK_KIND.BACKUP_RESTORE, label: 'Phục hồi tệp từ bản sao lưu' },
    { value: BACKGROUND_TASK_KIND.DISPOSAL_EXECUTE, label: 'Thực hiện huỷ tài liệu' },
    { value: BACKGROUND_TASK_KIND.SEARCH_REBUILD, label: 'Dựng lại chỉ mục tìm kiếm' },
];

export const BACKGROUND_TASK_URL = '/kho/core/background-task';
export const BACKGROUND_TASK_PAGE_SIZE = 20;
