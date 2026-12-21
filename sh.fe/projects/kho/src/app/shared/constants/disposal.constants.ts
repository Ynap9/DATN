import { BadgeTone, ITableBadge } from '@app/ui';

export const DISPOSAL_LIST_URL = '/kho/disposal/list';
export const DISPOSAL_PROPOSAL_URL = '/kho/disposal/proposal';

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
    RETAINED: 4,
} as const;

export const DISPOSAL_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: DISPOSAL_STATUS.REVIEW, label: 'Xem xét hủy', tone: 'amber' },
    { value: DISPOSAL_STATUS.EXTENDED, label: 'Đã gia hạn', tone: 'green' },
    { value: DISPOSAL_STATUS.DESTROYED, label: 'Đã huỷ', tone: 'gray' },
    { value: DISPOSAL_STATUS.RETAINED, label: 'Giữ lại', tone: 'blue' },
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

// Khớp DisposalProposalConst của BE
export const DISPOSAL_PROPOSAL_STATUS = {
    DRAFT: 1,
    PENDING_APPRAISAL: 2,
    APPRAISED: 3,
    DECIDED: 4,
    EXECUTING: 5,
    COMPLETED: 6,
    RETURNED: 7,
} as const;

export const DISPOSAL_PROPOSAL_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: DISPOSAL_PROPOSAL_STATUS.DRAFT, label: 'Nháp', tone: 'gray' },
    { value: DISPOSAL_PROPOSAL_STATUS.PENDING_APPRAISAL, label: 'Chờ thẩm định', tone: 'blue' },
    { value: DISPOSAL_PROPOSAL_STATUS.RETURNED, label: 'Trả lại', tone: 'red' },
    { value: DISPOSAL_PROPOSAL_STATUS.APPRAISED, label: 'Đã thẩm định', tone: 'green' },
    { value: DISPOSAL_PROPOSAL_STATUS.DECIDED, label: 'Đã quyết định', tone: 'green' },
    { value: DISPOSAL_PROPOSAL_STATUS.EXECUTING, label: 'Đang hủy', tone: 'amber' },
    { value: DISPOSAL_PROPOSAL_STATUS.COMPLETED, label: 'Đã hủy xong', tone: 'green' },
];

export const DISPOSAL_APPRAISAL = {
    AGREED: 1,
    DISAGREED: 2,
} as const;

export const DISPOSAL_APPRAISALS = [
    { value: DISPOSAL_APPRAISAL.AGREED, label: 'Đồng ý hủy', selectedClass: 'bg-[var(--app-accent-soft)] font-semibold text-[var(--app-accent)]' },
    { value: DISPOSAL_APPRAISAL.DISAGREED, label: 'Không đồng ý', selectedClass: 'bg-[var(--app-red-soft)] font-semibold text-[var(--app-red)]' },
];

export const DISPOSAL_EXECUTE_STATUS = {
    DESTROYED: 1,
    ERROR: 2,
} as const;

export const DISPOSAL_PROPOSAL_MAX_LENGTH = {
    TEXT: 2000,
    ITEM_NOTE: 1000,
    DECISION_NO: 100,
    DECISION_SIGNER: 200,
} as const;

export const DISPOSAL_PROPOSAL_PAGE_SIZE = 20;
// Nhịp hỏi lại khi đang thực hiện hủy
export const DISPOSAL_PROPOSAL_POLL_MS = 3000;

export function disposalProposalUrl(id: number) {
    return `${DISPOSAL_PROPOSAL_URL}/${id}`;
}

export function disposalStatusBadge(row: { status: number; statusName: string }): ITableBadge {
    const status = DISPOSAL_STATUSES.find((item) => item.value === row.status);
    return { label: row.statusName || status?.label || String(row.status), tone: status?.tone ?? 'gray' };
}
