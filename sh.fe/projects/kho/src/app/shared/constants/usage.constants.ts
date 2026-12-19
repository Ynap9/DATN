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
