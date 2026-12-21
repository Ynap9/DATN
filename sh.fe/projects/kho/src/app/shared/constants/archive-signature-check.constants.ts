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
    { value: ARCHIVE_SIGNATURE_STATUS.EXPIRING, label: 'Sắp hết hạn bảo vệ', tone: 'amber', colorClass: 'text-[var(--app-amber)]' },
    { value: ARCHIVE_SIGNATURE_STATUS.EXPIRED, label: 'Hết hạn bảo vệ', tone: 'red', colorClass: 'text-[var(--app-red)]' },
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

// Lý do không gia hạn được theo trạng thái; trạng thái không có ở đây thì gia hạn dấu thời gian lưu trữ được. Chữ ký sai hoặc bị thu hồi
// trước lúc ký thì đóng thêm dấu thời gian cũng không khắc phục được
export const ARCHIVE_SIGNATURE_LOCK_REASONS: Record<number, string> = {
    [ARCHIVE_SIGNATURE_STATUS.VALID]: 'Chữ ký còn được bảo vệ, chưa cần gia hạn',
    [ARCHIVE_SIGNATURE_STATUS.NO_SIGNATURE]: 'Văn bản chưa có chữ ký: ký bổ sung ở màn Ký số',
    [ARCHIVE_SIGNATURE_STATUS.READ_ERROR]: 'Không đọc được tệp để gia hạn',
    [ARCHIVE_SIGNATURE_STATUS.INVALID]: 'Chữ ký không hợp lệ, gia hạn không khắc phục được',
    [ARCHIVE_SIGNATURE_STATUS.REVOKED]: 'Chứng thư bị thu hồi trước lúc ký, gia hạn không khắc phục được',
};

export const ARCHIVE_SIGNATURE_PAGE_SIZE = 20;
// Khớp SignatureCheckConst.TIMESTAMP_MAX_DOCUMENTS của BE
export const ARCHIVE_SIGNATURE_MAX_TIMESTAMP = 200;
export const ARCHIVE_SIGNATURE_POLL_MS = 3000;
