import { BadgeTone, ITableBadge } from '@app/ui';

export const TEMPLATE_URL = '/kho/digital-signature/template';
export const SIGNING_BATCH_URL = '/kho/digital-signature/signing-batch';
export const SIGNING_BATCH_LIST_URL = '/kho/digital-signature/signing-batch-list';
export const SIGNATURE_CHECK_URL = '/kho/digital-signature/signature-check';
// Mở sẵn một lô ở màn Ký số (lô hệ thống dựng cho văn bản trên kho)
export const SIGNING_BATCH_ID_PARAM = 'batchId';
// Mở màn Ký số với nguồn kho lưu trữ chọn sẵn phông và lần nạp (từ tab Lần nạp của phông)
export const SIGNING_FONDS_ID_PARAM = 'fondsId';
export const SIGNING_ACCESSION_ID_PARAM = 'accessionId';

// Theo TemplateConst (BE): kiểu mẫu chọn lúc tạo, không đổi sau
export const TEMPLATE_KIND = {
    ARCHIVE: 1,
    STANDARD: 2,
    COPY: 3,
} as const;

export const TEMPLATE_KINDS: { value: number; label: string; hint: string }[] = [
    { value: TEMPLATE_KIND.ARCHIVE, label: 'Tài liệu lưu trữ (TT05)', hint: 'Chữ ký số khoá ở góc trên bên phải trang đầu, chữ đen Times New Roman 10' },
    { value: TEMPLATE_KIND.COPY, label: 'Bản sao có xác thực', hint: 'Chữ ký số hiện bằng chữ BẢN SAO ở góc trên bên phải trang đầu (TT05 Đ41.2)' },
    { value: TEMPLATE_KIND.STANDARD, label: 'Văn bản thường', hint: 'Tự đặt vị trí, màu, font và cỡ chữ' },
];

// Theo TemplatePositionConst (BE)
export const TEMPLATE_POSITION_KIND = {
    DIGITAL_SIGNATURE: 0,
    STAMP: 1,
    WET_SIGNATURE: 2,
} as const;

// Khối chữ ký số của mẫu TT05 do máy chủ đặt (TemplateConst.ARCHIVE_SIGNATURE_*), FE chỉ vẽ để xem
export const TEMPLATE_ARCHIVE_POSITION = { pageNumber: 1, xRatio: (595 - 8 - 170) / 595, yRatio: 8 / 842, widthRatio: 170 / 595, heightRatio: 30 / 842 } as const;
// Theo TemplateConst.COPY_SIGNATURE_* (BE): ngay dưới khối chữ ký của bản gốc
export const TEMPLATE_COPY_POSITION = { pageNumber: 1, xRatio: (595 - 8 - 60) / 595, yRatio: 38 / 842, widthRatio: 60 / 595, heightRatio: 16 / 842 } as const;
export const TEMPLATE_COPY_TEXT = 'BẢN SAO';

// Kiểu có chữ ký số do thông tư quy định: máy chủ đặt vị trí và chữ, người dùng không kéo được
export const isFixedSignatureKind = (kind: number | undefined) => kind === TEMPLATE_KIND.ARCHIVE || kind === TEMPLATE_KIND.COPY;
export const fixedSignaturePosition = (kind: number | undefined) => (kind === TEMPLATE_KIND.COPY ? TEMPLATE_COPY_POSITION : TEMPLATE_ARCHIVE_POSITION);

export const TEMPLATE_IMAGE_MAX_BYTES = 5 * 1024 * 1024;
export const TEMPLATE_IMAGE_ACCEPT = '.png,.jpg,.jpeg';
export const TEMPLATE_DEFAULT_FONT = 'Times New Roman';
export const TEMPLATE_FONTS = [TEMPLATE_DEFAULT_FONT, 'Arial', 'Verdana', 'Georgia', 'Courier New'];

// Theo SigningBatchConst (BE)
export const SIGNING_BATCH_STATUS = {
    NEW: 0,
    SIGNING: 1,
    DONE: 2,
    CANCELLED: 3,
    FAILED: 4,
    PAUSED: 5,
} as const;

export const SIGNING_BATCH_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: SIGNING_BATCH_STATUS.NEW, label: 'Mới tạo', tone: 'gray' },
    { value: SIGNING_BATCH_STATUS.SIGNING, label: 'Đang ký', tone: 'blue' },
    { value: SIGNING_BATCH_STATUS.DONE, label: 'Hoàn tất', tone: 'green' },
    { value: SIGNING_BATCH_STATUS.CANCELLED, label: 'Đã huỷ', tone: 'gray' },
    { value: SIGNING_BATCH_STATUS.FAILED, label: 'Lỗi', tone: 'red' },
    { value: SIGNING_BATCH_STATUS.PAUSED, label: 'Tạm dừng', tone: 'amber' },
];

export function getSigningBatchStatusBadge(status: number): ITableBadge {
    const item = SIGNING_BATCH_STATUSES.find((batchStatus) => batchStatus.value === status);
    return { label: item?.label ?? String(status), tone: item?.tone ?? 'gray' };
}

// Theo SigningBatchFileConst (BE)
export const SIGNING_FILE_STATUS = {
    PENDING: 0,
    SIGNING: 1,
    DONE: 2,
    FAILED: 3,
} as const;

export const SIGNING_FILE_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: SIGNING_FILE_STATUS.PENDING, label: 'Chờ ký', tone: 'gray' },
    { value: SIGNING_FILE_STATUS.SIGNING, label: 'Đang ký', tone: 'blue' },
    { value: SIGNING_FILE_STATUS.DONE, label: 'Đã ký', tone: 'green' },
    { value: SIGNING_FILE_STATUS.FAILED, label: 'Lỗi', tone: 'red' },
];

export function getSigningFileStatusBadge(status: number): ITableBadge {
    const item = SIGNING_FILE_STATUSES.find((fileStatus) => fileStatus.value === status);
    return { label: item?.label ?? String(status), tone: item?.tone ?? 'gray' };
}

export const SIGNING_UPLOAD_CHUNK_SIZE = 200;
export const SIGNING_PROGRESS_INTERVAL_MS = 2000;

// Mức PAdES (BE): B-T chưa đủ dữ liệu để kiểm lâu dài
export const PADES_LEVEL_B_T = 'B-T';
export const PADES_LEVEL_HINT = 'Chưa đủ dữ liệu kiểm lâu dài';

// Mã lỗi BE ký số mà FE xử lý riêng
export const SIGNING_ERROR_CODE = {
    BATCH_NOT_FOUND: 5604,
    SESSION_NOT_OPEN: 5619,
    CERTIFICATE_REVOKED: 5636,
    CERTIFICATE_STATUS_UNAVAILABLE: 5637,
    OTHER_BATCH_SIGNING: 5640,
    CERTIFICATE_NOT_RSA: 5641,
} as const;

// Mã lỗi của plugin (KetQuaKyDto.ma và data.ma của lỗi mo-phien / dong-phien)
export const PLUGIN_ERROR_CODE = {
    SESSION_CLOSED: 'PHIEN_DONG',
    TOKEN_REMOVED: 'TOKEN_RUT',
    OUT_OF_QUOTA: 'HET_LUOT',
    INVALID_DATA: 'DU_LIEU_SAI',
    REFUSED: 'TU_CHOI',
    SIGN_FAILED: 'KY_LOI',
} as const;

export const PLUGIN_STATUS_TIMEOUT_MS = 3000;

// Lô xóa được khi chưa ký hoặc đã kết thúc (SigningBatchConst.DELETABLE_STATUSES)
export const SIGNING_BATCH_DELETABLE_STATUSES: number[] = [SIGNING_BATCH_STATUS.NEW, SIGNING_BATCH_STATUS.DONE, SIGNING_BATCH_STATUS.CANCELLED, SIGNING_BATCH_STATUS.FAILED];
export const ZIP_JOB_POLL_INTERVAL_MS = 2000;
// Trạng thái job nén file đã ký: khớp SigningBatchConst.ZIP_STATUS_* của BE
export const ZIP_JOB_STATUS = {
    WAITING: 0,
    RUNNING: 1,
    DONE: 2,
    FAILED: 3,
} as const;

// Theo SignatureValidationConst (BE)
export const SIGNATURE_CONCLUSION = { VALID: 1, UNKNOWN: 2, INVALID: 3 } as const;
export const SIGNATURE_CONCLUSIONS: { value: number; label: string; tone: BadgeTone }[] = [
    { value: SIGNATURE_CONCLUSION.VALID, label: 'Hợp lệ', tone: 'green' },
    { value: SIGNATURE_CONCLUSION.UNKNOWN, label: 'Chưa xác định', tone: 'amber' },
    { value: SIGNATURE_CONCLUSION.INVALID, label: 'Không hợp lệ', tone: 'red' },
];
export const SIGNATURE_CONDITION_STATUS = { PASS: 1, FAIL: 2, UNKNOWN: 3 } as const;
export const SIGNATURE_CONDITION_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: SIGNATURE_CONDITION_STATUS.PASS, label: 'Đạt', tone: 'green' },
    { value: SIGNATURE_CONDITION_STATUS.FAIL, label: 'Không đạt', tone: 'red' },
    { value: SIGNATURE_CONDITION_STATUS.UNKNOWN, label: 'Chưa rõ', tone: 'amber' },
];
export const SIGNATURE_CONDITION_NAMES: Record<number, string> = {
    1: 'Toàn vẹn nội dung',
    2: 'Chữ ký đúng người ký',
    3: 'Dấu thời gian (TSA)',
    4: 'Hiệu lực lúc ký',
    5: 'Chuỗi chứng thư tin cậy',
};
// Theo SignatureToolConst (BE)
export const DIAGNOSTIC_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: 1, label: 'Bình thường', tone: 'green' },
    { value: 2, label: 'Cần xem lại', tone: 'amber' },
    { value: 3, label: 'Lỗi', tone: 'red' },
];
export const SIGNATURE_CHECK_ACCEPT = '.pdf';
export const PLUGIN_SESSION_HEADER = 'X-Phien-Ky';
