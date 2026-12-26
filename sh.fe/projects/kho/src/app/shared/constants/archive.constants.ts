import { BadgeTone } from '@app/ui';

export const ARCHIVE_DOSSIER_URL = '/kho/archive/dossier';
export const ARCHIVE_DOCUMENT_URL = '/kho/archive/document';
export const ARCHIVE_TOPIC_URL = '/kho/archive/topic';
export const FONDS_URL = '/kho/archive/fonds';
export const ARCHIVE_INTEGRITY_URL = '/kho/archive/integrity';
export const ARCHIVE_STORAGE_MEDIUM_URL = '/kho/archive/storage-medium';

// Đường dẫn màn một đợt kiểm tra tài liệu
export function archiveIntegrityRunUrl(runId: number) {
    return `${ARCHIVE_INTEGRITY_URL}/run/${runId}`;
}

// Dữ liệu lưu trữ đi theo cấp: hồ sơ của một phông
export function fondsDossierUrl(fondsId: number) {
    return `${FONDS_URL}/${fondsId}/dossier`;
}

// Dữ liệu lưu trữ đi theo cấp: văn bản của một hồ sơ
export function dossierDocumentUrl(dossierId: number) {
    return `${ARCHIVE_DOSSIER_URL}/${dossierId}/document`;
}

// Tên mục menu và gốc breadcrumb của luồng Phông → Hồ sơ → Văn bản
export const ARCHIVE_DATA_LABEL = 'Dữ liệu lưu trữ';

// Đường dẫn màn so trùng của một hồ sơ chờ xử lý trùng
export function archiveDuplicateUrl(dossierId: number) {
    return `${ARCHIVE_DOSSIER_URL}/${dossierId}/duplicate`;
}

// Trạng thái hồ sơ: khớp ArchiveConst.STATUS_* của BE
export const ARCHIVE_DOSSIER_STATUS = {
    ACTIVE: 1,
    PENDING_DUPLICATE: 2,
    DISPOSAL_REVIEW: 3,
    REJECTED: 4,
    // Hồ sơ thu nộp chờ phê duyệt; không có trong bộ lọc Hồ sơ lưu trữ
    PENDING_APPROVAL: 5,
    DESTROYED: 6,
} as const;

export const ARCHIVE_DOSSIER_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: ARCHIVE_DOSSIER_STATUS.ACTIVE, label: 'Đang lưu', tone: 'green' },
    { value: ARCHIVE_DOSSIER_STATUS.PENDING_DUPLICATE, label: 'Chờ xử lý trùng', tone: 'amber' },
    { value: ARCHIVE_DOSSIER_STATUS.DISPOSAL_REVIEW, label: 'Xem xét hủy', tone: 'red' },
    { value: ARCHIVE_DOSSIER_STATUS.REJECTED, label: 'Không tiếp nhận', tone: 'gray' },
    { value: ARCHIVE_DOSSIER_STATUS.DESTROYED, label: 'Đã hủy', tone: 'gray' },
];

// Trạng thái lần nộp: khớp AccessionConst.STATUS_* của BE
export const ACCESSION_STATUS = {
    PROCESSING: 1,
    SUCCEEDED: 2,
    FAILED: 3,
} as const;

export const ACCESSION_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: ACCESSION_STATUS.PROCESSING, label: 'Đang xử lý', tone: 'amber' },
    { value: ACCESSION_STATUS.SUCCEEDED, label: 'Thành công', tone: 'green' },
    { value: ACCESSION_STATUS.FAILED, label: 'Lỗi', tone: 'red' },
];

// Kết quả từng ZIP của lần nộp: khớp AccessionConst.PACKAGE_* của BE
export const ACCESSION_PACKAGE_STATUS = {
    PENDING: 0,
    PASSED: 1,
    FAILED: 2,
    SKIPPED_DUPLICATE: 3,
    PENDING_DUPLICATE: 4,
    CHECKING: 5,
} as const;

export const ACCESSION_PACKAGE_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: ACCESSION_PACKAGE_STATUS.PENDING, label: 'Chờ đọc', tone: 'gray' },
    { value: ACCESSION_PACKAGE_STATUS.PASSED, label: 'Đã nạp', tone: 'green' },
    { value: ACCESSION_PACKAGE_STATUS.FAILED, label: 'Lỗi', tone: 'red' },
    { value: ACCESSION_PACKAGE_STATUS.SKIPPED_DUPLICATE, label: 'Bỏ do trùng trong lần nộp', tone: 'gray' },
    { value: ACCESSION_PACKAGE_STATUS.PENDING_DUPLICATE, label: 'Chờ xử lý trùng', tone: 'amber' },
    { value: ACCESSION_PACKAGE_STATUS.CHECKING, label: 'Đang kiểm', tone: 'blue' },
];

// Trạng thái gói thu nộp (TN-B): cùng mã với gói nạp nhưng chữ theo màn Gói đã nộp
export const SUBMISSION_PACKAGE_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: ACCESSION_PACKAGE_STATUS.CHECKING, label: 'Đang kiểm', tone: 'blue' },
    { value: ACCESSION_PACKAGE_STATUS.PASSED, label: 'Hợp lệ', tone: 'green' },
    { value: ACCESSION_PACKAGE_STATUS.FAILED, label: 'Lỗi', tone: 'red' },
];

// Toán tử lọc theo trường: khớp ArchiveConst.OPERATOR_* của BE
export const ARCHIVE_OPERATOR = {
    CONTAINS: 'CONTAINS',
    EQUALS: 'EQUALS',
    BETWEEN: 'BETWEEN',
} as const;

export const ARCHIVE_OPERATOR_LABELS: Record<string, string> = {
    [ARCHIVE_OPERATOR.CONTAINS]: 'Chứa',
    [ARCHIVE_OPERATOR.EQUALS]: 'Bằng',
    [ARCHIVE_OPERATOR.BETWEEN]: 'Trong khoảng',
};

// Kiểu dữ liệu trường: khớp PackageSchemaFieldConst.DATA_TYPE_* của BE
export const ARCHIVE_FIELD_DATA_TYPE = {
    TEXT: 1,
    NUMBER: 2,
    DATE: 3,
    BOOLEAN: 4,
} as const;

// Trường có / không lưu "1" / "0" như EAD
export const ARCHIVE_BOOLEAN_OPTIONS = [
    { value: '1', label: 'Có' },
    { value: '0', label: 'Không' },
];

// Giá trị đúng của trường có / không trong gói: khớp ArchiveConst.BOOLEAN_TRUE của BE
export const ARCHIVE_BOOLEAN_TRUE = '1';

// Ngày lọc gửi BE dạng dd/MM/yyyy như giá trị trong gói
export const ARCHIVE_FILTER_DATE_FORMAT = 'dd/mm/yy';

// Độ dài tối đa lý do quyết định so trùng: khớp ArchiveConst.DECISION_NOTE_MAX_LENGTH của BE
export const ARCHIVE_DECISION_NOTE_MAX_LENGTH = 1000;

// Ba cách quyết hồ sơ trùng mã: khớp ArchiveConst.DUPLICATE_DECISION_* của BE
export const DUPLICATE_DECISION = {
    REJECT: 1,
    REPLACE: 2,
    SUFFIX: 3,
} as const;

export const DUPLICATE_DECISIONS: { value: number; label: string; icon: string }[] = [
    { value: DUPLICATE_DECISION.REJECT, label: 'Không tiếp nhận', icon: 'pi pi-times' },
    { value: DUPLICATE_DECISION.REPLACE, label: 'Tiếp nhận thay thế', icon: 'pi pi-replay' },
    { value: DUPLICATE_DECISION.SUFFIX, label: 'Tiếp nhận thêm phụ tố', icon: 'pi pi-plus' },
];

// Kết quả so tệp hai hồ sơ trùng mã: khớp ArchiveConst.COMPARE_RESULT_* của BE
export const DUPLICATE_COMPARE_RESULTS: { value: number; label: string; tone: BadgeTone }[] = [
    { value: 1, label: 'Giống hết', tone: 'green' },
    { value: 2, label: 'Giống một phần', tone: 'amber' },
    { value: 3, label: 'Khác hẳn', tone: 'red' },
];

// Tên RECORDSTATUS gói khai (TT05 Phụ lục I): khớp ArchiveConst.RECORD_STATUS_NAMES của BE
export const RECORD_STATUS_NAMES: Record<string, string> = {
    NEW: 'Tạo mới',
    SUPPLEMENT: 'Bổ sung',
    REPLACEMENT: 'Thay thế',
    TEST: 'Kiểm tra',
    OTHER: 'Khác',
};

// Tổng dung lượng tối đa các ZIP một lần nạp: khớp ArchiveConst.MAX_UPLOAD_BYTES của BE
export const ARCHIVE_IMPORT_MAX_TOTAL_BYTES = 2 * 1024 * 1024 * 1024;

// Phạm vi tab Lịch sử xử lý: khớp PreservationEventConst.SCOPE_* của BE
export const PRESERVATION_EVENT_SCOPE = {
    ALL: 0,
    DOSSIER: 1,
    DOCUMENT: 2,
} as const;

export const PRESERVATION_EVENT_SCOPES = [
    { value: PRESERVATION_EVENT_SCOPE.ALL, label: 'Hồ sơ và tài liệu' },
    { value: PRESERVATION_EVENT_SCOPE.DOSSIER, label: 'Chỉ hồ sơ' },
    { value: PRESERVATION_EVENT_SCOPE.DOCUMENT, label: 'Chỉ tài liệu' },
];

// Loại sự kiện PREMIS: khớp PreservationEventConst.TYPE_LABELS của BE
export const PRESERVATION_EVENT_TYPES = [
    { value: 'information package creation', label: 'Tiếp nhận gói, dựng gói AIP' },
    { value: 'message digest calculation', label: 'Niêm phong gói AIP' },
    { value: 'fixity check', label: 'Kiểm mã băm' },
    { value: 'metadata modification', label: 'Sửa đặc tả' },
    { value: 'accession', label: 'Tiếp nhận hồ sơ trùng' },
    { value: 'deaccession', label: 'Không tiếp nhận hồ sơ trùng' },
    { value: 'appraisal', label: 'Xác định giá trị' },
    { value: 'digital signature generation', label: 'Ký số tệp' },
    { value: 'replication', label: 'Phục hồi tệp từ bản sao lưu' },
    { value: 'deletion', label: 'Huỷ tài liệu' },
];

// Kết quả sự kiện: khớp PreservationEventConst.OUTCOME_* của BE
export const PRESERVATION_EVENT_OUTCOMES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: 1, label: 'Thành công', tone: 'green' },
    { value: 2, label: 'Lỗi', tone: 'red' },
];

// Badge theo danh sách giá trị; giá trị lạ hiện chính nó, màu xám
export function findBadge(options: { value: number; label: string; tone: BadgeTone }[], value: number) {
    const option = options.find((item) => item.value === value);
    return { label: option?.label ?? String(value), tone: option?.tone ?? ('gray' as BadgeTone) };
}

// Rút gọn SHA-256: 8 ký tự đầu … 4 ký tự cuối
export function shortSha(sha: string) {
    return sha.length > 12 ? `${sha.slice(0, 8)}…${sha.slice(-4)}` : sha;
}

// Dung lượng tệp cho người đọc
export function formatFileSize(bytes: number) {
    if (bytes >= 1024 * 1024 * 1024) return `${(bytes / 1024 / 1024 / 1024).toLocaleString('vi-VN', { maximumFractionDigits: 2 })} GB`;
    if (bytes >= 1024 * 1024) return `${(bytes / 1024 / 1024).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} MB`;
    return `${Math.max(1, Math.round(bytes / 1024)).toLocaleString('vi-VN')} KB`;
}

// Mã thời hạn lưu trữ và chế độ sử dụng cho ô lọc: theo danh mục mã TT05 BE seed (nhóm maintenance, mode)
export const ARCHIVE_MAINTENANCES = [
    { value: '01', label: '01 · Vĩnh viễn' },
    { value: '02', label: '02 · 70 năm' },
    { value: '03', label: '03 · 50 năm' },
    { value: '04', label: '04 · 30 năm' },
    { value: '05', label: '05 · 20 năm' },
    { value: '06', label: '06 · 10 năm' },
    { value: '07', label: '07 · Khác' },
];

export const ARCHIVE_MODES = [
    { value: '01', label: '01 · Công khai' },
    { value: '02', label: '02 · Sử dụng có điều kiện' },
    { value: '03', label: '03 · Mật' },
];

// Tên nhóm kèm số thứ tự như cây phông ("II. Tư pháp", "2.1.1. Đăng ký kết hôn"); BE trả số đã có dấu chấm cuối, nhóm hệ thống không có số
export function archiveGroupLabel(group: { number: string | null; name: string }) {
    return group.number ? `${group.number} ${group.name}` : group.name;
}

// Giá trị mã kèm tên kiểu "01 · Vĩnh viễn"; không có tên thì chỉ mã
export function codeWithName(code: string | null | undefined, name: string | null | undefined) {
    if (!code) return null;
    return name ? `${code} · ${name}` : code;
}

// Ngày lọc dạng dd/MM/yyyy như giá trị trong gói
export function formatFilterDate(date: Date | null) {
    if (!date) return null;
    return `${String(date.getDate()).padStart(2, '0')}/${String(date.getMonth() + 1).padStart(2, '0')}/${date.getFullYear()}`;
}

export function parseFilterDate(value: string | null | undefined) {
    const match = value ? /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(value) : null;
    return match ? new Date(Number(match[3]), Number(match[2]) - 1, Number(match[1])) : null;
}

export function archiveDocumentEditUrl(documentId: number) {
    return `${ARCHIVE_DOCUMENT_URL}/${documentId}`;
}

// Loại dòng Lịch sử sửa
export const ARCHIVE_EDIT_LOG_KIND = {
    EDIT: 1,
    RESTORE: 2,
    MOVE_GROUP: 3,
} as const;

// Mã lỗi BE của luồng sửa đặc tả cần xử lý riêng trên màn
export const ARCHIVE_EDIT_ERROR = {
    NO_CHANGE: 2142,
    DOSSIER_MAINTENANCE_TOO_SHORT: 2143,
} as const;

// Thẻ hồ sơ sửa được, theo thứ tự ô của hộp Sửa đặc tả; (*) bắt buộc như BE
export const ARCHIVE_DOSSIER_EDIT_FIELDS = [
    'title', 'source', 'startDate', 'endDate', 'language', 'keyword', 'numberOfPaper', 'maintenance', 'mode', 'format', 'inforSign', 'confidenceLevel',
    'paperFileCode', 'description',
] as const;

export const ARCHIVE_DOSSIER_REQUIRED_FIELDS: readonly string[] = ['title', 'startDate', 'endDate', 'language', 'maintenance', 'mode'];

// Số năm của mã thời hạn để tính năm hết hạn (năm kết thúc + số năm); 01 Vĩnh viễn và 07 Khác không có, cùng bảng với BE
export const ARCHIVE_MAINTENANCE_YEARS: Record<string, number> = { '02': 70, '03': 50, '04': 30, '05': 20, '06': 10 };

export const ARCHIVE_FIELD_SOURCE_INTERNAL = 2;

// Ô chữ dài hơn mức này dùng textarea
export const ARCHIVE_LONG_TEXT_LENGTH = 255;
// Độ dài tối đa của chuyên đề: khớp TopicConst của BE
export const TOPIC_MAX_LENGTH = {
    NAME: 300,
    DESCRIPTION: 2000,
} as const;

// Thời gian hồ sơ theo năm: một năm thì ghi một số, khác năm thì "từ–đến"
export function dossierYearText(fromYear: number | null, toYear: number | null) {
    return fromYear && toYear && fromYear !== toYear ? `${fromYear}–${toYear}` : String(fromYear ?? toYear ?? '');
}

// Phông: khớp FondsConst của BE
export const FONDS_TYPE = {
    FONDS: 1,
    WORK: 2,
    COLLECTION: 3,
} as const;

export const FONDS_TYPES: { value: number; label: string }[] = [
    { value: FONDS_TYPE.FONDS, label: 'Phông' },
    { value: FONDS_TYPE.WORK, label: 'Công trình' },
    { value: FONDS_TYPE.COLLECTION, label: 'Sưu tập' },
];

export const FONDS_STATUS = {
    OPEN: 1,
    CLOSED: 2,
} as const;

export const FONDS_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: FONDS_STATUS.OPEN, label: 'Mở', tone: 'green' },
    { value: FONDS_STATUS.CLOSED, label: 'Đóng', tone: 'gray' },
];

// 6 kiểu phương án phân loại theo hướng dẫn chỉnh lý
export const FONDS_CLASSIFICATION_TYPES: { value: number; label: string }[] = [
    { value: 1, label: 'Cơ cấu tổ chức – thời gian' },
    { value: 2, label: 'Thời gian – cơ cấu tổ chức' },
    { value: 3, label: 'Mặt hoạt động – thời gian' },
    { value: 4, label: 'Thời gian – mặt hoạt động' },
    { value: 5, label: 'Vấn đề – thời gian' },
    { value: 6, label: 'Thời gian – vấn đề' },
];

// Cùng biểu thức FondsConst.CODE_PATTERN (BE) để báo sớm; BE vẫn kiểm lại
export const FONDS_CODE_PATTERN = /^[A-Z0-9_]{1,50}$/;

export const FONDS_LANGUAGE_SEPARATOR = ',';

export const FONDS_MAX_LENGTH = {
    CODE: 50,
    NAME: 300,
    NOTE: 1000,
    CLOSE_BASIS: 500,
    CLOSE_REASON: 1000,
    GROUP_NAME: 300,
} as const;

// Nhóm lớn / vừa / nhỏ
export const FONDS_GROUP_MAX_LEVEL = 3;

export const FONDS_GROUP_MOVE = {
    UP: 1,
    DOWN: 2,
} as const;
