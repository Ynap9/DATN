import { BadgeTone } from '@app/ui';

// Trạng thái đăng ký nộp: khớp SubmissionConst.REGISTRATION_STATUS_* của BE
export const REGISTRATION_STATUS = {
    DRAFT: 1,
    WAITING_CONFIRM: 2,
    NEED_REVISION: 3,
    AGREED: 4,
    SUBMITTING: 5,
    WAITING_RECEIVE: 6,
    PROCESSING: 7,
    PROPOSED: 8,
    REJECTED: 9,
    COMPLETED: 10,
} as const;

export const REGISTRATION_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: REGISTRATION_STATUS.DRAFT, label: 'Nháp', tone: 'gray' },
    { value: REGISTRATION_STATUS.WAITING_CONFIRM, label: 'Chờ xác nhận', tone: 'amber' },
    { value: REGISTRATION_STATUS.NEED_REVISION, label: 'Cần sửa mục lục', tone: 'red' },
    { value: REGISTRATION_STATUS.AGREED, label: 'Đã đồng ý', tone: 'green' },
    { value: REGISTRATION_STATUS.SUBMITTING, label: 'Đang nộp', tone: 'blue' },
    { value: REGISTRATION_STATUS.WAITING_RECEIVE, label: 'Chờ tiếp nhận', tone: 'amber' },
    { value: REGISTRATION_STATUS.PROCESSING, label: 'Đang xử lý', tone: 'blue' },
    { value: REGISTRATION_STATUS.PROPOSED, label: 'Đã trình', tone: 'blue' },
    { value: REGISTRATION_STATUS.REJECTED, label: 'Từ chối', tone: 'red' },
    { value: REGISTRATION_STATUS.COMPLETED, label: 'Hoàn thành', tone: 'green' },
];

// Loại mục lục quyết loại gói nộp (TT05 Đ20.3k)
export const CATALOG_TYPE = { DOSSIER: 1, DOCUMENT: 2 } as const;
export const CATALOG_TYPES: { value: number; label: string }[] = [
    { value: CATALOG_TYPE.DOSSIER, label: 'Mục lục hồ sơ (8 cột) → gói SIP_hoso' },
    { value: CATALOG_TYPE.DOCUMENT, label: 'Mục lục tài liệu (6 cột) → gói SIP_tailieu' },
];

export const PAPER_STATUSES: { value: number; label: string }[] = [
    { value: 1, label: 'Đã nộp' },
    { value: 2, label: 'Chưa nộp' },
    { value: 3, label: 'Khác' },
];

export const SUBMIT_METHOD = {
    DIRECT: 1,
    ONLINE: 2,
} as const;

// Biên bản thu nộp khi nộp trực tiếp (TT05 Đ22.2đ), khớp SubmissionConst.HANDOVER_* của BE
export const HANDOVER_MAX_LENGTH = {
    SHORT_TEXT: 255,
    LONG_TEXT: 2000,
    DEVICE_COUNT: 1000,
} as const;

export const SUBMIT_METHODS: { value: number; label: string }[] = [
    { value: 1, label: 'Trực tiếp' },
    { value: 2, label: 'Trực tuyến' },
];

// Lý do từ chối TT05 Đ21.3; c và d bắt buộc ghi chú
export const REJECT_REASONS: { value: number; label: string; noteLabel: string | null }[] = [
    { value: 1, label: 'a) Không đúng thành phần hồ sơ, tài liệu nộp', noteLabel: null },
    { value: 2, label: 'b) Thông tin khai báo chưa rõ ràng, chưa đầy đủ', noteLabel: null },
    { value: 3, label: 'c) Tổng dung lượng vượt quá năng lực xử lý của Hệ thống', noteLabel: 'Phương án và kế hoạch thu' },
    { value: 4, label: 'd) Trường hợp khác', noteLabel: 'Lý do' },
];

// Mức độ tiếp cận theo bảng mã mode; 03 Mật không được nộp nên không có trong ô chọn
export const CATALOG_ACCESS_MODES: { value: string; label: string }[] = [
    { value: '01', label: '01 · Công khai' },
    { value: '02', label: '02 · Có điều kiện' },
];
export const CATALOG_SOURCES: { value: string; label: string }[] = [
    { value: '0', label: '0 · Văn bản đi' },
    { value: '1', label: '1 · Văn bản đến' },
];

export const REGISTRATION_MAX_LENGTH = {
    SUBMISSION_SYMBOL: 20,
    PROPOSED_FONDS_NAME: 500,
    PAPER_NOTE: 500,
    CONTENT_SUMMARY: 2000,
    CONTACT_NAME: 100,
    CONTACT_TITLE: 100,
    CONTACT_PHONE: 20,
    CONTACT_EMAIL: 100,
    LONG_TEXT: 2000,
    DIGITIZATION_PROJECT: 500,
    AGREED_TEXT: 1000,
    CATALOG_CODE: 100,
    CATALOG_TITLE: 1000,
    CATALOG_NOTE: 2000,
    REVIEW_COMMENT: 2000,
} as const;

export const REGISTRATION_URL = '/kho/submission/registration';
export const REGISTRATION_NEW_PATH = 'new';
export const REGISTRATION_PAGE_SIZE = 20;
export const REGISTRATION_YEAR_FROM = 2020;

// Nộp gói (TT05 Đ22): nộp khi Đã đồng ý / Đang nộp; tab Gói đã nộp hiện từ Đã đồng ý trở đi
export const PACKAGE_UPLOAD_STATUSES: number[] = [REGISTRATION_STATUS.AGREED, REGISTRATION_STATUS.SUBMITTING];
export const PACKAGE_TAB_STATUSES: number[] = [
    REGISTRATION_STATUS.AGREED,
    REGISTRATION_STATUS.SUBMITTING,
    REGISTRATION_STATUS.WAITING_RECEIVE,
    REGISTRATION_STATUS.PROCESSING,
    REGISTRATION_STATUS.PROPOSED,
    REGISTRATION_STATUS.COMPLETED,
];

// Tài liệu kèm theo hồ sơ nộp (TT05 Đ22.1a): khớp SubmissionConst.ATTACHMENT_KIND_* của BE
export const ATTACHMENT_KINDS = [
    { value: 1, label: 'Lịch sử đơn vị hình thành phông' },
    { value: 2, label: 'Lịch sử phông / khối tài liệu' },
    { value: 3, label: 'Phương án phân loại' },
    { value: 4, label: 'Hướng dẫn xác định giá trị tài liệu' },
];
export const ATTACHMENT_ACCEPT = '.pdf,.docx,.xlsx';
export const ATTACHMENT_EXTENSIONS = ['.pdf', '.docx', '.xlsx'];

// Tiếp nhận và xử lý nghiệp vụ (TT05 Đ23, Đ24): danh sách từ Chờ tiếp nhận trở đi
export const RECEIVE_URL = '/kho/submission/receive';
export const RECEIVE_PAGE_SIZE = 20;
export const RECEIVE_STATUSES = REGISTRATION_STATUSES.filter((item) =>
    ([REGISTRATION_STATUS.WAITING_RECEIVE, REGISTRATION_STATUS.PROCESSING, REGISTRATION_STATUS.PROPOSED, REGISTRATION_STATUS.COMPLETED] as number[]).includes(item.value),
);
// Kết quả đánh giá văn bản / hồ sơ: khớp SubmissionConst.REVIEW_RESULT_* của BE
export const REVIEW_RESULT = { PASSED: 1, FAILED: 2 } as const;
export const REVIEW_RESULTS: { value: number; label: string; tone: BadgeTone }[] = [
    { value: REVIEW_RESULT.PASSED, label: 'Đạt', tone: 'green' },
    { value: REVIEW_RESULT.FAILED, label: 'Không đạt', tone: 'red' },
];
// Phê duyệt thu nộp (TT05 Đ25): danh sách Đã trình và Hoàn thành
export const APPROVAL_URL = '/kho/submission/approval';
export const APPROVAL_PAGE_SIZE = 20;
export const APPROVAL_STATUSES = REGISTRATION_STATUSES.filter((item) => ([REGISTRATION_STATUS.PROPOSED, REGISTRATION_STATUS.COMPLETED] as number[]).includes(item.value));
export const APPROVAL_MAX_LENGTH = { DECISION_NO: 50, SEND_BACK_REASON: 1000, MINUTES_INPUT: 1000 } as const;

// Văn bản phê duyệt: khớp SubmissionApprovalConst.MINUTES_* của BE
export const MINUTES_KIND = { DECISION: 1, SUBMISSION: 2, HANDOVER_PACKAGE: 3, DELIVERY: 4, RETURN: 5 } as const;
export const MINUTES_KINDS: { value: number; label: string; templateCode: string }[] = [
    { value: MINUTES_KIND.DECISION, label: 'Quyết định phê duyệt hồ sơ, tài liệu nộp', templateCode: 'QD_PHEDUYET' },
    { value: MINUTES_KIND.SUBMISSION, label: 'Biên bản thu nộp hồ sơ, tài liệu', templateCode: 'BB_THUNOP' },
    { value: MINUTES_KIND.HANDOVER_PACKAGE, label: 'Biên bản thu nộp (nộp trực tiếp)', templateCode: 'BB_NHANGOI' },
    { value: MINUTES_KIND.DELIVERY, label: 'Biên bản giao nhận hồ sơ, tài liệu', templateCode: 'BB_GIAONHAN' },
    { value: MINUTES_KIND.RETURN, label: 'Biên bản hồ sơ, tài liệu trả lại', templateCode: 'BB_TRALAI' },
];
export const MINUTES_STATUS = { DRAFT: 1, ARCHIVE_SIGNED: 2, BOTH_SIGNED: 3 } as const;
export const MINUTES_FILE_VERSION = { GENERATED: 1, SIGNED: 2, AGENCY_SIGNED: 3 } as const;
export const MINUTES_SIGNED_ACCEPT = '.pdf,application/pdf';
export const RETURN_ZIP_STATUS = { NONE: 0, WAITING: 1, RUNNING: 2, READY: 3, FAILED: 4 } as const;
export const RETURN_ZIP_POLL_MS = 3000;

// Lưu trữ đã ký mà còn chờ cơ quan nộp ký thì màu xanh dương, đủ chữ ký thì xanh lá
export function minutesBadge(status: number, needAgencySign: boolean): { label: string; tone: BadgeTone } {
    if (status === MINUTES_STATUS.BOTH_SIGNED) return { label: 'Hai bên đã ký', tone: 'green' };
    if (status === MINUTES_STATUS.ARCHIVE_SIGNED) return { label: 'Lưu trữ đã ký', tone: needAgencySign ? 'blue' : 'green' };
    return { label: 'Nháp', tone: 'gray' };
}

// Hồ sơ quá trình thu nộp (TT05 Đ25.5d): trạng thái nén ZIP khớp SubmissionDossierConst.ZIP_STATUS_* của BE
export const PROCESS_ZIP_STATUS = { NONE: 0, WAITING: 1, RUNNING: 2, READY: 3, FAILED: 4 } as const;
export const PROCESS_ZIP_POLL_MS = 2000;
// Màn chỉ xem hồ sơ quá trình của link báo cáo thu nộp, khớp SubmissionDossierConst.REPORT_LINK_FORMAT của BE
export const SUBMISSION_REPORT_URL = '/kho/submission/report';

// Nguồn nộp đến hạn: khớp SubmissionDueConst.STATUS_* của BE; nhãn trên bảng lấy statusName vì số tháng cảnh báo theo quy tắc nghiệp vụ
export const SUBMISSION_DUE_URL = '/kho/submission/due';
export const SUBMISSION_DUE_PAGE_SIZE = 20;
export const SUBMISSION_DUE_STATUS = { OVERDUE: 1, DUE_SOON: 2, REGISTERED: 3, NOT_DUE: 4 } as const;
export const SUBMISSION_DUE_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: SUBMISSION_DUE_STATUS.OVERDUE, label: 'Quá hạn', tone: 'red' },
    { value: SUBMISSION_DUE_STATUS.DUE_SOON, label: 'Sắp đến hạn', tone: 'amber' },
    { value: SUBMISSION_DUE_STATUS.REGISTERED, label: 'Đã có đăng ký', tone: 'green' },
    { value: SUBMISSION_DUE_STATUS.NOT_DUE, label: 'Chưa đến hạn', tone: 'gray' },
];

export const RECEIVE_MAX_LENGTH = {
    REVIEW_REASON: 2000,
    SHORT_TEXT: 255,
    LONG_TEXT: 2000,
} as const;
