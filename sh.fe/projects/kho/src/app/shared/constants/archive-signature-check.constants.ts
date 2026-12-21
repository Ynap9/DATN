import { BadgeTone } from '@app/ui';

// Khác màn "Kiểm tra chữ ký" của Ký số (tải tệp lên kiểm từng tệp)
export const ARCHIVE_SIGNATURE_CHECK_URL = '/kho/archive/signature-check';

// Trạng thái chữ ký: khớp SignatureCheckConst của BE
export const ARCHIVE_SIGNATURE_STATUS = {
    REVOKED: 1,
    INVALID: 2,
    EXPIRED: 3,
    EXPIRING: 4,
    UNKNOWN: 5,
    VALID: 6,
    NO_SIGNATURE: 7,
    READ_ERROR: 8,
} as const;

// Xếp theo thẻ số liệu trên màn; colorClass là màu số khi có văn bản ở trạng thái đó
export const ARCHIVE_SIGNATURE_STATUSES: { value: number; label: string; tone: BadgeTone; colorClass: string }[] = [
    { value: ARCHIVE_SIGNATURE_STATUS.VALID, label: 'Hợp lệ', tone: 'green', colorClass: 'text-[var(--app-accent)]' },
    { value: ARCHIVE_SIGNATURE_STATUS.EXPIRING, label: 'Sắp hết hạn', tone: 'amber', colorClass: 'text-[var(--app-amber)]' },
    { value: ARCHIVE_SIGNATURE_STATUS.EXPIRED, label: 'Đã hết hạn', tone: 'red', colorClass: 'text-[var(--app-red)]' },
    { value: ARCHIVE_SIGNATURE_STATUS.REVOKED, label: 'Bị thu hồi', tone: 'red', colorClass: 'text-[var(--app-red)]' },
    { value: ARCHIVE_SIGNATURE_STATUS.INVALID, label: 'Không hợp lệ', tone: 'red', colorClass: 'text-[var(--app-red)]' },
    { value: ARCHIVE_SIGNATURE_STATUS.NO_SIGNATURE, label: 'Không có chữ ký', tone: 'gray', colorClass: '' },
    { value: ARCHIVE_SIGNATURE_STATUS.UNKNOWN, label: 'Không xác định', tone: 'gray', colorClass: '' },
    { value: ARCHIVE_SIGNATURE_STATUS.READ_ERROR, label: 'Lỗi đọc tệp', tone: 'red', colorClass: 'text-[var(--app-red)]' },
];

// Bốn trạng thái vào thông báo chuông; màn mở ra lọc sẵn
export const ARCHIVE_SIGNATURE_WARNING_STATUSES: number[] = [
    ARCHIVE_SIGNATURE_STATUS.REVOKED,
    ARCHIVE_SIGNATURE_STATUS.INVALID,
    ARCHIVE_SIGNATURE_STATUS.EXPIRED,
    ARCHIVE_SIGNATURE_STATUS.EXPIRING,
];

// Lý do không ký lại được theo trạng thái; trạng thái không có ở đây thì ký lại được
export const ARCHIVE_SIGNATURE_LOCK_REASONS: Record<number, string> = {
    [ARCHIVE_SIGNATURE_STATUS.VALID]: 'Chữ ký còn hợp lệ, không cần ký lại',
    [ARCHIVE_SIGNATURE_STATUS.NO_SIGNATURE]: 'Văn bản chưa có chữ ký: ký bổ sung ở màn Ký số',
    [ARCHIVE_SIGNATURE_STATUS.READ_ERROR]: 'Không đọc được tệp để ký lại',
};

export const ARCHIVE_SIGNATURE_PAGE_SIZE = 20;
// Khớp SignatureCheckConst.RESIGN_MAX_DOCUMENTS của BE
export const ARCHIVE_SIGNATURE_MAX_RESIGN = 200;
export const ARCHIVE_SIGNATURE_POLL_MS = 3000;
