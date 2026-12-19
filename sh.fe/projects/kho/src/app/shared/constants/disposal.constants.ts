import { BadgeTone, ITableBadge } from '@app/ui';

export const DISPOSAL_LIST_URL = '/kho/disposal/list';

// Khớp DisposalConst của BE
export const DISPOSAL_REASON = {
    DUPLICATE: 1,
    EXPIRED: 2,
} as const;

export const DISPOSAL_REASONS = [
    { value: DISPOSAL_REASON.DUPLICATE, label: 'Trùng lặp' },
    { value: DISPOSAL_REASON.EXPIRED, label: 'Hết thời hạn lưu trữ' },
];

export const DISPOSAL_STATUS = {
    REVIEW: 1,
    EXTENDED: 2,
    DESTROYED: 3,
} as const;

export const DISPOSAL_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: DISPOSAL_STATUS.REVIEW, label: 'Xem xét hủy', tone: 'amber' },
    { value: DISPOSAL_STATUS.EXTENDED, label: 'Đã gia hạn', tone: 'green' },
    { value: DISPOSAL_STATUS.DESTROYED, label: 'Đã huỷ', tone: 'gray' },
];

export const DISPOSAL_LEVEL = {
    DOSSIER: 'dossier',
    DOCUMENT: 'document',
} as const;

export const DISPOSAL_MAX_LENGTH = {
    NOTE: 1000,
    REASON: 1000,
    SYMBOL_NO: 100,
    PLACE_NAME: 100,
} as const;

export function disposalStatusBadge(row: { status: number; statusName: string }): ITableBadge {
    const status = DISPOSAL_STATUSES.find((item) => item.value === row.status);
    return { label: row.statusName || status?.label || String(row.status), tone: status?.tone ?? 'gray' };
}
