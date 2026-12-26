import { BadgeTone } from '@app/ui';

export const PACKAGE_SESSION_URL = '/kho/packaging/package';
export const PACKAGE_CONFIG_URL = '/kho/packaging/config';

// Id phiên đang mở, để F5 / mở lại màn quay về đúng phiên
export const PACKAGE_SESSION_STORAGE_KEY = 'packaging.session';

// Theo PackageConst (BE)
export const PACKAGE_TYPE = {
    AIP_HOSO: 1,
    AIP_TAILIEU: 2,
    SIP_HOSO: 3,
    SIP_TAILIEU: 4,
    DIP: 5,
} as const;

export const PACKAGE_TYPE_OPTIONS = [
    { value: PACKAGE_TYPE.AIP_HOSO, label: 'AIP hồ sơ' },
    { value: PACKAGE_TYPE.AIP_TAILIEU, label: 'AIP tài liệu' },
    { value: PACKAGE_TYPE.SIP_HOSO, label: 'SIP hồ sơ' },
    { value: PACKAGE_TYPE.SIP_TAILIEU, label: 'SIP tài liệu' },
    { value: PACKAGE_TYPE.DIP, label: 'DIP' },
];

// Theo PackageSchemaConst (BE); sheet cấp gói luôn gửi kèm
export const PACKAGE_METADATA_TYPE = {
    PACKAGE: 1,
    TEXT: 2,
    PICTURE: 3,
    MEDIA: 4,
} as const;

export const PACKAGE_DOCUMENT_TYPE_OPTIONS = [
    { value: PACKAGE_METADATA_TYPE.TEXT, label: 'Văn bản' },
    { value: PACKAGE_METADATA_TYPE.PICTURE, label: 'Ảnh' },
    { value: PACKAGE_METADATA_TYPE.MEDIA, label: 'Ghi âm - ghi hình' },
];

// Theo PackageSessionConst (BE)
export const PACKAGE_SESSION_STATUS = {
    PENDING: 'pending',
    RUNNING: 'running',
    PASSED: 'passed',
    WARNING: 'warning',
    FAILED: 'failed',
    CANCELLED: 'cancelled',
} as const;

export const PACKAGE_SESSION_RUNNING_STATUSES: string[] = [PACKAGE_SESSION_STATUS.PENDING, PACKAGE_SESSION_STATUS.RUNNING];
export const PACKAGE_SESSION_BUILDABLE_STATUSES: string[] = [PACKAGE_SESSION_STATUS.PASSED, PACKAGE_SESSION_STATUS.WARNING, PACKAGE_SESSION_STATUS.FAILED];

// Nhãn + màu của phiên, gói và file (cùng bộ trạng thái)
export const PACKAGE_SESSION_STATUS_VIEWS: Record<string, { label: string; tone: BadgeTone }> = {
    [PACKAGE_SESSION_STATUS.PENDING]: { label: 'Chờ kiểm', tone: 'gray' },
    [PACKAGE_SESSION_STATUS.RUNNING]: { label: 'Đang kiểm', tone: 'blue' },
    [PACKAGE_SESSION_STATUS.PASSED]: { label: 'Đạt', tone: 'green' },
    [PACKAGE_SESSION_STATUS.WARNING]: { label: 'Cảnh báo', tone: 'amber' },
    [PACKAGE_SESSION_STATUS.FAILED]: { label: 'Lỗi', tone: 'red' },
    [PACKAGE_SESSION_STATUS.CANCELLED]: { label: 'Đã huỷ', tone: 'gray' },
};

// Câu kết luận của cả phiên khác nhãn của gói / file
export const PACKAGE_SESSION_CONCLUSIONS: Record<string, string> = {
    [PACKAGE_SESSION_STATUS.PASSED]: 'Đạt',
    [PACKAGE_SESSION_STATUS.WARNING]: 'Đạt, có cảnh báo',
    [PACKAGE_SESSION_STATUS.FAILED]: 'Có lỗi',
    [PACKAGE_SESSION_STATUS.CANCELLED]: 'Đã huỷ',
};

// Theo PackageBuildConst (BE)
export const PACKAGE_BUILD_STATUS = {
    RUNNING: 'running',
    DONE: 'done',
    FAILED: 'failed',
} as const;

export const PACKAGE_FILE_ROLE_EXCEL = 'excel';

export const PACKAGE_EXCEL_EXTENSION = '.xlsx';
export const PACKAGE_LEGACY_EXCEL_EXTENSION = '.xls';
export const PACKAGE_PDF_EXTENSION = '.pdf';

// Đuôi file tài liệu BE nhận theo loại (PackageSessionConst.DATA_EXTENSIONS)
export const PACKAGE_DATA_EXTENSIONS: Record<number, string[]> = {
    [PACKAGE_METADATA_TYPE.TEXT]: [PACKAGE_PDF_EXTENSION],
    [PACKAGE_METADATA_TYPE.PICTURE]: ['.jpg', '.jpeg', '.png', '.gif', '.tif', '.tiff', PACKAGE_PDF_EXTENSION],
    [PACKAGE_METADATA_TYPE.MEDIA]: ['.mp4', '.mpg', '.mpeg', '.avi', '.wmv', '.mov', '.qt', '.mp3', '.wma', '.aac', '.wav'],
};

// File do hệ điều hành / Office tự sinh trong thư mục, bỏ qua như BE; so tên chữ thường. "~$" là file khoá khi đang mở tài liệu Office
export const PACKAGE_SYSTEM_FILE_NAMES = ['thumbs.db', '.ds_store', 'desktop.ini'];
export const PACKAGE_OFFICE_LOCK_FILE_PREFIX = '~$';

const MB = 1024 * 1024;
export const PACKAGE_MAX_DOCUMENT_BYTES = 100 * MB;
export const PACKAGE_MAX_MEDIA_BYTES = 1024 * MB;
// BE nhận ≤ 200 file và ≤ 2 GB mỗi request; lô FE dừng ở 1,5 GB để còn chỗ cho phần đầu multipart
export const PACKAGE_UPLOAD_MAX_FILES = 200;
export const PACKAGE_UPLOAD_MAX_BYTES = 1536 * MB;

export const PACKAGE_DOCUMENT_PAGE_SIZE = 20;
// Điểm ghép cột (×100) dưới mốc này tô cam để người dùng soát lại
export const PACKAGE_MATCH_SCORE_WARNING = 90;

// Theo PackageSessionDomainService / PackageSession.StartBuild (BE)
export const PACKAGE_FONDS_CODE_PATTERN = /^[A-Za-z0-9_-]{1,50}$/;
export const PACKAGE_ARCHIVE_MAX_LENGTH = 100;

export const PACKAGE_SESSION_ERROR_CODE = {
    BACKGROUND_JOB_UNAVAILABLE: 211,
    SESSION_START_INVALID: 6704,
    SESSION_FINISHED: 6705,
    SESSION_NOT_FOUND: 6706,
} as const;

export const PACKAGE_BUILD_ERROR_CODES: number[] = [6710, 6711, 6712, 6713, 6714];

// Khoảng hỏi bù trạng thái tác vụ nền sau sự kiện cuối
export const JOB_POLL_MS = 2000;
