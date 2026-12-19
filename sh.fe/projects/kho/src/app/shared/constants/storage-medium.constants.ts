import { BadgeTone, ITableBadge } from '@app/ui';

// Khớp StorageMediumConst của BE
export const STORAGE_MEDIUM_TYPES = [
    { value: 1, label: 'Ổ cứng máy chủ' },
    { value: 2, label: 'Mảng lưu trữ' },
    { value: 3, label: 'Băng từ' },
    { value: 4, label: 'Đĩa quang' },
    { value: 5, label: 'Khác' },
];

export const STORAGE_MEDIUM_PURPOSES = [
    { value: 1, label: 'Lưu chính' },
    { value: 2, label: 'Sao lưu' },
];

export const STORAGE_MEDIUM_STATUS = {
    IN_USE: 1,
    CONVERTED: 2,
    RETIRED: 3,
} as const;

export const STORAGE_MEDIUM_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: STORAGE_MEDIUM_STATUS.IN_USE, label: 'Đang dùng', tone: 'blue' },
    { value: STORAGE_MEDIUM_STATUS.CONVERTED, label: 'Đã chuyển đổi', tone: 'gray' },
    { value: STORAGE_MEDIUM_STATUS.RETIRED, label: 'Ngừng dùng', tone: 'gray' },
];

// Cờ hạn chuyển đổi (chỉ phương tiện Đang dùng): vàng còn dưới 6 tháng, đỏ đã qua hạn
export const STORAGE_MEDIUM_DEADLINE = {
    NONE: 0,
    SOON: 1,
    OVERDUE: 2,
} as const;

export const STORAGE_MEDIUM_DEADLINES = [
    { value: STORAGE_MEDIUM_DEADLINE.SOON, label: 'Sắp tới hạn chuyển đổi' },
    { value: STORAGE_MEDIUM_DEADLINE.OVERDUE, label: 'Quá hạn chuyển đổi' },
];

export const STORAGE_MEDIUM_MAX_LENGTH = {
    CODE: 50,
    NAME: 300,
    SERIAL_NUMBER: 200,
    LOCATION: 300,
    NOTE: 2000,
} as const;

export const STORAGE_MEDIUM_DURABILITY_YEARS_MAX = 1000;

// Badge cột Trạng thái: phương tiện Đang dùng thì cờ hạn thay cho chữ Đang dùng, Đã chuyển đổi kèm mã phương tiện thay thế
export function storageMediumBadge(row: { status: number; deadlineState: number; replacedByCode?: string | null }): ITableBadge {
    if (row.status === STORAGE_MEDIUM_STATUS.IN_USE && row.deadlineState === STORAGE_MEDIUM_DEADLINE.OVERDUE) return { label: 'Quá hạn chuyển đổi', tone: 'red' };
    if (row.status === STORAGE_MEDIUM_STATUS.IN_USE && row.deadlineState === STORAGE_MEDIUM_DEADLINE.SOON) return { label: 'Sắp tới hạn', tone: 'amber' };
    const status = STORAGE_MEDIUM_STATUSES.find((item) => item.value === row.status);
    const label = status?.label ?? String(row.status);
    return { label: row.status === STORAGE_MEDIUM_STATUS.CONVERTED && row.replacedByCode ? `${label} → ${row.replacedByCode}` : label, tone: status?.tone ?? 'gray' };
}

// Dung lượng lưu theo GB, từ 1000 GB hiện TB cho gọn
export function formatCapacity(gb?: number | null) {
    if (gb === null || gb === undefined) return '';
    return gb >= 1000 ? `${+(gb / 1000).toFixed(2)} TB` : `${+gb.toFixed(2)} GB`;
}
