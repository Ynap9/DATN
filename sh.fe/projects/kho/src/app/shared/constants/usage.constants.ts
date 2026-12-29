import { BadgeTone } from '@app/ui';

export const USAGE_PUBLISH_URL = '/kho/usage/publish';
export const USAGE_SEARCH_URL = '/kho/usage/search';

// Mức công bố hồ sơ: khớp PublishConst.LEVEL_* của BE
export const PUBLISH_LEVEL = {
    HIDDEN: 1,
    CATALOG: 2,
    FULL_TEXT: 3,
} as const;

export const PUBLISH_LEVELS: { value: number; label: string; shortLabel: string; description: string; tone: BadgeTone }[] = [
    { value: PUBLISH_LEVEL.HIDDEN, label: 'Ẩn', shortLabel: 'Ẩn', description: 'Độc giả không tìm thấy', tone: 'gray' },
    { value: PUBLISH_LEVEL.CATALOG, label: 'Công bố mục lục', shortLabel: 'Mục lục', description: 'Thấy thông tin hồ sơ và mục lục văn bản', tone: 'blue' },
    { value: PUBLISH_LEVEL.FULL_TEXT, label: 'Công bố toàn văn', shortLabel: 'Toàn văn', description: 'Xem văn bản qua bản đọc, không tải', tone: 'green' },
];

// Badge mức công bố ở bảng: tên ngắn cho gọn cột
export function publishLevelBadge(level: number): { label: string; tone: BadgeTone } {
    const option = PUBLISH_LEVELS.find((item) => item.value === level);
    return { label: option?.shortLabel ?? String(level), tone: option?.tone ?? 'gray' };
}

// Trạng thái đề xuất công bố: khớp PublishConst.STATUS_* của BE
export const PUBLISH_REQUEST_STATUS = {
    PENDING: 1,
    APPROVED: 2,
    REJECTED: 3,
} as const;

export const PUBLISH_REQUEST_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: PUBLISH_REQUEST_STATUS.PENDING, label: 'Chờ duyệt', tone: 'amber' },
    { value: PUBLISH_REQUEST_STATUS.APPROVED, label: 'Đã duyệt', tone: 'green' },
    { value: PUBLISH_REQUEST_STATUS.REJECTED, label: 'Từ chối', tone: 'red' },
];

// Khoanh vùng theo đối tượng độc giả (ReaderConst của BE). Ô chọn dùng 0 cho "Cả hai" vì ô chọn coi null là chưa chọn; gửi BE thì đổi về null
export const SCOPE_ALL = 0;
export const SCOPE_ALL_LABEL = 'Cả hai';

export const NATIONALITY_SCOPES = [
    { value: SCOPE_ALL, label: 'Cả trong nước và nước ngoài' },
    { value: 1, label: 'Trong nước' },
    { value: 2, label: 'Nước ngoài' },
];

export const ORGANIZATION_SCOPES = [
    { value: SCOPE_ALL, label: 'Cả nội bộ và bên ngoài' },
    { value: 1, label: 'Nội bộ' },
    { value: 2, label: 'Bên ngoài' },
];

export function scopeToApi(value: number | null) {
    return value === SCOPE_ALL ? null : value;
}

export function scopeToControl(value: number | null) {
    return value ?? SCOPE_ALL;
}

// Tên ngắn của khoanh vùng ở bảng: null = Cả hai
export function scopeLabel(options: { value: number; label: string }[], value: number | null) {
    return value === null ? SCOPE_ALL_LABEL : (options.find((option) => option.value === value)?.label ?? String(value));
}

// Chế độ sử dụng của hồ sơ (bảng mã mode): có điều kiện không công bố toàn văn, mật không công bố
export const MODE_CONDITIONAL = '02';
export const MODE_SECRET = '03';

// Mức công bố cao nhất mà chế độ sử dụng cho phép; BE tự hạ về mức này khi lưu hồ sơ
export function maxPublishLevel(mode: string | null) {
    if (mode === MODE_SECRET) return PUBLISH_LEVEL.HIDDEN;
    return mode === MODE_CONDITIONAL ? PUBLISH_LEVEL.CATALOG : PUBLISH_LEVEL.FULL_TEXT;
}

export const PUBLISH_MAX_LENGTH = {
    REASON: 2000,
    NOTE: 2000,
} as const;

export const PUBLISH_MAX_DOSSIERS = 1000;

// Loại hồ sơ khi tra cứu: khớp ArchiveConst.KIND_* của BE
export const ARCHIVE_KINDS = [
    { value: 1, label: 'Hồ sơ' },
    { value: 2, label: 'Gói tài liệu' },
];

export const SEARCH_PAGE_SIZE = 20;
export const SEARCH_KEYWORD_MAX_LENGTH = 200;
// Cờ trong history.state khi mở hồ sơ từ kết quả tra cứu: nút Quay lại lùi lịch sử để giữ bộ lọc
export const SEARCH_BACK_STATE = 'fromSearch';

// Khoảng năm ngắn gọn: một năm thì in một số
export function yearRange(fromYear?: number | null, toYear?: number | null) {
    if (!fromYear && !toYear) return '';
    if (!fromYear || !toYear || fromYear === toYear) return String(fromYear || toYear);
    return `${fromYear} – ${toYear}`;
}

export const USAGE_READER_URL = '/kho/usage/reader';
export const USAGE_REQUEST_URL = '/kho/usage/request';
export const USAGE_MY_REQUEST_URL = '/kho/usage/my-request';
export const USAGE_MY_REQUEST_NEW_PATH = 'new';
export const READER_REGISTER_URL = '/auth/reader-register';
export const USAGE_PAGE_SIZE = 20;

// Đăng ký độc giả: khớp ReaderConst của BE
export const READER_STATUS = {
    PENDING: 1,
    APPROVED: 2,
    REJECTED: 3,
} as const;

export const READER_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: READER_STATUS.PENDING, label: 'Chờ duyệt', tone: 'amber' },
    { value: READER_STATUS.APPROVED, label: 'Đã duyệt', tone: 'green' },
    { value: READER_STATUS.REJECTED, label: 'Từ chối', tone: 'red' },
];

export const READER_ORGANIZATION_SCOPES = [
    { value: 1, label: 'Nội bộ' },
    { value: 2, label: 'Bên ngoài' },
];
export const READER_ORGANIZATION_EXTERNAL = 2;

export const READER_MAX_LENGTH = {
    FULL_NAME: 200,
    NATIONALITY_NAME: 100,
    IDENTITY_NO: 20,
    EMAIL: 256,
    PHONE: 20,
    ADDRESS: 500,
    ORGANIZATION: 300,
    PRIORITY_NOTE: 500,
    RESEARCH_TOPIC: 1000,
    NOTE: 2000,
    REASON: 1000,
} as const;
export const READER_ATTACHMENT_MAX_BYTES = 10 * 1024 * 1024;
export const READER_ATTACHMENT_ACCEPT = '.pdf,.jpg,.jpeg,.png';
// Số định danh / hộ chiếu làm tên đăng nhập nên chỉ nhận chữ và số
export const READER_IDENTITY_NO_PATTERN = /^[A-Za-z0-9]+$/;

// Phiếu yêu cầu: khớp UsageRequestConst của BE
export const REQUEST_KIND = {
    READ: 1,
    COPY: 2,
    INFO: 3,
} as const;

export const REQUEST_KINDS = [
    { value: REQUEST_KIND.READ, label: 'Đọc' },
    { value: REQUEST_KIND.COPY, label: 'Sao chép' },
    { value: REQUEST_KIND.INFO, label: 'Cung cấp thông tin' },
];

export const REQUEST_STATUS = {
    WAITING: 1,
    REVIEWING: 2,
    DONE: 3,
    REJECTED: 4,
    CANCELLED: 5,
    PROCESSING: 6,
    RESULT_PENDING: 7,
} as const;

export const REQUEST_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: REQUEST_STATUS.WAITING, label: 'Chờ xét', tone: 'amber' },
    { value: REQUEST_STATUS.REVIEWING, label: 'Đang xét', tone: 'blue' },
    { value: REQUEST_STATUS.PROCESSING, label: 'Đang xử lý', tone: 'blue' },
    { value: REQUEST_STATUS.RESULT_PENDING, label: 'Chờ phê duyệt kết quả', tone: 'amber' },
    { value: REQUEST_STATUS.DONE, label: 'Đã trả kết quả', tone: 'green' },
    { value: REQUEST_STATUS.REJECTED, label: 'Từ chối', tone: 'red' },
    { value: REQUEST_STATUS.CANCELLED, label: 'Độc giả huỷ', tone: 'gray' },
];

export const REQUEST_OPEN_STATUSES: number[] = [REQUEST_STATUS.WAITING, REQUEST_STATUS.REVIEWING];

export const REQUEST_ITEM_STATUS = {
    WAITING: 1,
    AGREED: 2,
    REJECTED: 3,
    AT_STATE: 4,
    STATE_AGREED: 5,
    STATE_REJECTED: 6,
} as const;

export const REQUEST_ITEM_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: REQUEST_ITEM_STATUS.WAITING, label: 'Chờ xét', tone: 'gray' },
    { value: REQUEST_ITEM_STATUS.AGREED, label: 'Đồng ý', tone: 'green' },
    { value: REQUEST_ITEM_STATUS.REJECTED, label: 'Từ chối', tone: 'red' },
    { value: REQUEST_ITEM_STATUS.AT_STATE, label: 'Trình QLNN', tone: 'amber' },
    { value: REQUEST_ITEM_STATUS.STATE_AGREED, label: 'QLNN đồng ý', tone: 'green' },
    { value: REQUEST_ITEM_STATUS.STATE_REJECTED, label: 'QLNN từ chối', tone: 'red' },
];

// Dòng đã có ý kiến cuối của viên chức / QLNN, được đưa vào đợt trình Lãnh đạo
export const REQUEST_ITEM_DECIDED_STATUSES: number[] = [
    REQUEST_ITEM_STATUS.AGREED,
    REQUEST_ITEM_STATUS.REJECTED,
    REQUEST_ITEM_STATUS.STATE_AGREED,
    REQUEST_ITEM_STATUS.STATE_REJECTED,
];
export const REQUEST_ITEM_GRANTED_STATUSES: number[] = [REQUEST_ITEM_STATUS.AGREED, REQUEST_ITEM_STATUS.STATE_AGREED];

export const DELIVERY_METHOD = {
    ACCOUNT: 1,
    EMAIL: 2,
    PICKUP: 3,
    POST: 4,
} as const;

export const DELIVERY_METHODS = [
    { value: DELIVERY_METHOD.ACCOUNT, label: 'Qua tài khoản trên Hệ thống' },
    { value: DELIVERY_METHOD.EMAIL, label: 'Qua thư điện tử' },
    { value: DELIVERY_METHOD.PICKUP, label: 'Nhận giấy tại lưu trữ' },
    { value: DELIVERY_METHOD.POST, label: 'Gửi theo địa chỉ' },
];
export const PAPER_DELIVERY_METHODS: number[] = [DELIVERY_METHOD.PICKUP, DELIVERY_METHOD.POST];

export const COPY_FORMAT = { DIGITAL: 1, PAPER: 2 } as const;
export const COPY_FORMATS = [
    { value: COPY_FORMAT.DIGITAL, label: 'Bản số' },
    { value: COPY_FORMAT.PAPER, label: 'Bản giấy' },
];

export const AUTH_TYPE = { NONE: 1, CERTIFIED: 2, DIP: 3 } as const;
export const AUTH_TYPES = [
    { value: AUTH_TYPE.NONE, label: 'Không xác thực' },
    { value: AUTH_TYPE.CERTIFIED, label: 'Có xác thực' },
    { value: AUTH_TYPE.DIP, label: 'Gói DIP' },
];

export const REQUEST_MAX_LENGTH = {
    PURPOSE: 2000,
    RESEARCH_TOPIC: 1000,
    DELIVERY_ADDRESS: 500,
    OPINION: 1000,
    INFO_TOPIC: 1000,
    INFO_DESCRIPTION: 2000,
    RESULT_NOTE: 2000,
    PAPER_NOTE: 1000,
} as const;
export const REQUEST_EVIDENCE_ACCEPT = '.pdf,.jpg,.jpeg,.png';
export const REQUEST_EVIDENCE_MAX_BYTES = 10 * 1024 * 1024;

// Phiếu cung cấp thông tin (TT05 Đ44): trích xuất / tổng hợp ký số trước khi trả
export const INFO_FORM = { CATALOG: 1, EXTRACT: 2, SUMMARY: 3 } as const;
export const INFO_FORMS = [
    { value: INFO_FORM.CATALOG, label: 'Danh mục tài liệu theo chủ đề', description: 'Chọn tối đa số trường tin cho phép' },
    { value: INFO_FORM.EXTRACT, label: 'Thông tin trích xuất', description: 'Nguyên văn, có chỉ dẫn địa chỉ lưu trữ, có xác thực' },
    { value: INFO_FORM.SUMMARY, label: 'Thông tin tổng hợp', description: 'Báo cáo theo chủ đề, có xác thực' },
];
export const INFO_RESULT_PDF_ACCEPT = '.pdf';
export const INFO_RESULT_EXTRA_ACCEPT = '.xlsx,.docx';
export const INFO_RESULT_MAX_BYTES = 50 * 1024 * 1024;
export const INFO_RESULT_EXTRAS_LIMIT = 5;

// Bản cấp: khớp UsageCopyConst của BE
export const COPY_KIND = {
    READING: 1,
    COPY: 2,
    CERTIFIED: 3,
    DIP: 4,
    PAPER: 5,
    INFO_RESULT: 6,
} as const;

export const COPY_STATUS = {
    CREATING: 1,
    WAITING_SIGN: 2,
    READY: 3,
    EXPIRED: 4,
    PURGED: 5,
    FAILED: 6,
    WAITING_PACKAGE: 7,
} as const;

export const COPY_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: COPY_STATUS.CREATING, label: 'Đang tạo', tone: 'blue' },
    { value: COPY_STATUS.WAITING_SIGN, label: 'Chờ ký', tone: 'amber' },
    { value: COPY_STATUS.READY, label: 'Sẵn sàng', tone: 'green' },
    { value: COPY_STATUS.EXPIRED, label: 'Hết hạn', tone: 'gray' },
    { value: COPY_STATUS.PURGED, label: 'Đã xoá', tone: 'gray' },
    { value: COPY_STATUS.FAILED, label: 'Lỗi', tone: 'red' },
    { value: COPY_STATUS.WAITING_PACKAGE, label: 'Chờ đóng gói', tone: 'amber' },
];

// Giỏ phiếu đang lập của độc giả, giữ ở trình duyệt tới khi gửi
export const USAGE_CART_STORAGE_KEY = 'kho.usage.cart';

// Theo dõi hạn chung: khớp TrackingConst của BE
export const USAGE_TRACKING_URL = '/kho/usage/tracking';

export const TRACKING_TYPE = {
    REGISTRATION_CONFIRM: 1,
    REGISTRATION_APPROVE: 2,
    READER: 3,
    REQUEST_READ: 4,
    REQUEST_COPY: 5,
    REQUEST_INFO: 6,
} as const;

export const TRACKING_TYPES: { value: number; label: string }[] = [
    { value: TRACKING_TYPE.REGISTRATION_CONFIRM, label: 'Đăng ký nộp chờ xác nhận' },
    { value: TRACKING_TYPE.REGISTRATION_APPROVE, label: 'Đăng ký nộp Đã trình' },
    { value: TRACKING_TYPE.READER, label: 'Đăng ký độc giả' },
    { value: TRACKING_TYPE.REQUEST_READ, label: 'Phiếu đọc' },
    { value: TRACKING_TYPE.REQUEST_COPY, label: 'Phiếu sao chép' },
    { value: TRACKING_TYPE.REQUEST_INFO, label: 'Phiếu cung cấp thông tin' },
];

export const TRACKING_REQUEST_TYPES: number[] = [TRACKING_TYPE.REQUEST_READ, TRACKING_TYPE.REQUEST_COPY, TRACKING_TYPE.REQUEST_INFO];

export const TRACKING_DUE_STATE = {
    OVERDUE: 1,
    TODAY: 2,
    IN_TIME: 3,
    OVERDUE_OR_TODAY: 4,
} as const;

export const TRACKING_DUE_STATES: { value: number; label: string }[] = [
    { value: TRACKING_DUE_STATE.OVERDUE_OR_TODAY, label: 'Quá hạn và đến hạn' },
    { value: TRACKING_DUE_STATE.OVERDUE, label: 'Quá hạn' },
    { value: TRACKING_DUE_STATE.TODAY, label: 'Đến hạn hôm nay' },
    { value: TRACKING_DUE_STATE.IN_TIME, label: 'Còn hạn' },
];

// Sổ phục vụ độc giả (TT06/2025 PL VI, VIII): khớp LedgerConst của BE
export const USAGE_LEDGER_URL = '/kho/usage/ledger';

export const LEDGER_KIND = {
    READER: 1,
    READ_REQUEST: 2,
    COPY_REQUEST: 3,
    AUTH: 4,
} as const;

export const LEDGER_KINDS: { value: number; label: string; path: string }[] = [
    { value: LEDGER_KIND.READER, label: 'Đăng ký độc giả', path: 'reader' },
    { value: LEDGER_KIND.READ_REQUEST, label: 'Phiếu yêu cầu đọc', path: 'read-request' },
    { value: LEDGER_KIND.COPY_REQUEST, label: 'Phiếu yêu cầu sao và xác thực', path: 'copy-request' },
    { value: LEDGER_KIND.AUTH, label: 'Xác thực tài liệu', path: 'auth' },
];

export const LEDGER_PLACE_NAME_MAX_LENGTH = 100;
