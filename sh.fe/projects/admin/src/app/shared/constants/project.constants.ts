import { BadgeTone, ITableBadge, TagSeverity } from '@/shared/models/data-table.models';

export const PROJECT_URL = '/admin/construction/project';

export const PROJECT_STATUS = {
    DOING: 2,
    ACCEPTING: 3,
    DONE: 4,
    EXPIRED: 5,
    // Chỉ vào qua giải phóng kho (từ Đã xong), không mở lại được
    ARCHIVED: 6,
} as const;

// Dự án đang nghiệm thu / đã xong mới đưa vào lô ký số
export const PROJECT_SIGNABLE_STATUSES: number[] = [PROJECT_STATUS.ACCEPTING, PROJECT_STATUS.DONE];

export const PROJECT_STATUSES: { value: number; label: string; severity: TagSeverity; tone: BadgeTone }[] = [
    { value: PROJECT_STATUS.DOING, label: 'Đang triển khai', severity: 'info', tone: 'blue' },
    { value: PROJECT_STATUS.ACCEPTING, label: 'Đang nghiệm thu', severity: 'contrast', tone: 'amber' },
    { value: PROJECT_STATUS.DONE, label: 'Đã xong', severity: 'success', tone: 'green' },
    { value: PROJECT_STATUS.EXPIRED, label: 'Hết hạn', severity: 'danger', tone: 'red' },
    { value: PROJECT_STATUS.ARCHIVED, label: 'Lưu trữ', severity: 'secondary', tone: 'gray' },
];

// Chữ trạng thái khiến dự án chỉ xem với người đang dùng, null = sửa được; khớp Project.EnsureEditable của BE:
// Đã xong / Hết hạn chỉ SuperAdmin qua, Lưu trữ thì Admin / SuperAdmin qua
export function getProjectReadonlyText(status: number, isAdmin: boolean, isSuperAdmin: boolean): string | null {
    if (status === PROJECT_STATUS.ARCHIVED) return isAdmin || isSuperAdmin ? null : 'đã lưu trữ';
    if (isSuperAdmin) return null;
    if (status === PROJECT_STATUS.DONE) return 'đã xong';
    if (status === PROJECT_STATUS.EXPIRED) return 'đã hết hạn';
    return null;
}

// Thành viên / chia phiếu đóng (BE 818): Đã xong / Hết hạn đóng với mọi người kể cả SuperAdmin, Lưu trữ chỉ mở với Admin
export function isProjectMemberClosed(status: number, isAdmin: boolean): boolean {
    if (status === PROJECT_STATUS.ARCHIVED) return !isAdmin;
    return status === PROJECT_STATUS.DONE || status === PROJECT_STATUS.EXPIRED;
}

// Chữ trạng thái trên banner chỉ xem của Thành viên / Chia phiếu
export function getProjectMemberClosedText(status: number): string {
    return status === PROJECT_STATUS.ARCHIVED ? 'đã lưu trữ' : 'đã xong / hết hạn';
}

// Nhãn trạng thái dùng chung cho bảng và thẻ; giá trị lạ hiện số kèm tone gray
export function getProjectStatusBadge(status: number): ITableBadge {
    const item = PROJECT_STATUSES.find((projectStatus) => projectStatus.value === status);
    return { label: item?.label ?? String(status), tone: item?.tone ?? 'gray' };
}

export const ACCEPTANCE_REASON_MIN = 10;
export const ACCEPTANCE_REASON_MAX = 1000;
