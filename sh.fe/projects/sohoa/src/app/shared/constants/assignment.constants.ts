export const ASSIGNMENT_URL = '/sohoa/operation/assignment';

// Vai trò giao việc = đúng tên role hệ thống BE (RoleConstants)
export const ASSIGNMENT_ROLE = {
    DATA: 'Data',
    QA: 'QA',
} as const;

export type AssignmentRole = (typeof ASSIGNMENT_ROLE)[keyof typeof ASSIGNMENT_ROLE];

// Khớp BE: ≤ 1000 hộp / hồ sơ mỗi lần giao
export const ASSIGNMENT_ITEMS_MAX = 1000;
export const ASSIGNMENT_TREE_PAGE_SIZE = 20;
export const ASSIGNMENT_MEMBER_PAGE_SIZE = 20;
export const ASSIGNMENT_TICKET_PAGE_SIZE = 10;

// Trạng thái phiếu khớp AssignmentConst BE
export const ASSIGNMENT_STATUS = {
    ACTIVE: 1,
    CANCELLED: 2,
    DONE: 3,
} as const;

export const ASSIGNMENT_STATUS_LABELS: Record<number, string> = {
    [ASSIGNMENT_STATUS.ACTIVE]: 'Đang làm',
    [ASSIGNMENT_STATUS.CANCELLED]: 'Đã huỷ',
    [ASSIGNMENT_STATUS.DONE]: 'Xong',
};

// Chia nhiều người: đơn vị và cách chia khớp AssignmentConst.BULK_* của BE
export const BULK_UNIT = {
    DOCUMENT: 'DOCUMENT',
    BOX: 'BOX',
    PROFILE: 'PROFILE',
} as const;

export type BulkUnit = (typeof BULK_UNIT)[keyof typeof BULK_UNIT];

export const BULK_UNIT_OPTIONS: { value: BulkUnit; label: string; hint: string }[] = [
    { value: BULK_UNIT.DOCUMENT, label: 'Văn bản', hint: 'Chia từng văn bản lẻ, một hồ sơ có thể chia cho nhiều người.' },
    { value: BULK_UNIT.BOX, label: 'Hộp', hint: 'Mỗi hộp giao nguyên cho một người.' },
    { value: BULK_UNIT.PROFILE, label: 'Hồ sơ', hint: 'Mỗi hồ sơ giao nguyên cho một người.' },
];

export const BULK_MODE = {
    BY_PROGRESS: 'BY_PROGRESS',
    EVEN: 'EVEN',
    SEQUENTIAL: 'SEQUENTIAL',
    ROUND_ROBIN: 'ROUND_ROBIN',
    MANUAL: 'MANUAL',
} as const;

export type BulkMode = (typeof BULK_MODE)[keyof typeof BULK_MODE];

export const BULK_MODE_OPTIONS: { value: BulkMode; label: string; hint: string }[] = [
    {
        value: BULK_MODE.BY_PROGRESS,
        label: 'Theo tiến độ',
        hint: 'Người làm nhanh nhận nhiều hơn để cả nhóm xong gần cùng lúc; tính theo năng suất 14 ngày gần nhất và việc đang giữ ở mọi dự án.',
    },
    { value: BULK_MODE.EVEN, label: 'Chia đều', hint: 'Cân bằng số văn bản giữa mọi người.' },
    { value: BULK_MODE.SEQUENTIAL, label: 'Tuần tự', hint: 'Giao người đầu tới trần phiếu rồi mới sang người sau.' },
    { value: BULK_MODE.ROUND_ROBIN, label: 'Xoay vòng', hint: 'Lần lượt xoay vòng từng {unit} qua mỗi người.' },
    { value: BULK_MODE.MANUAL, label: 'Nhập tay', hint: 'Tự nhập số {unit} cho từng người.' },
];

// Tên đơn vị trong câu ("số hồ sơ") và tiêu đề cột nhập tay
export const BULK_UNIT_NAMES: Record<BulkUnit, string> = {
    [BULK_UNIT.DOCUMENT]: 'văn bản',
    [BULK_UNIT.BOX]: 'hộp',
    [BULK_UNIT.PROFILE]: 'hồ sơ',
};

// Nguồn năng suất của cách chia Theo tiến độ, khớp AssignmentConst.SPEED_SOURCE_* của BE
export const BULK_SPEED_SOURCE = {
    SELF: 'SELF',
    GROUP_MEDIAN: 'GROUP_MEDIAN',
    NONE: 'NONE',
} as const;

export const BULK_SPEED_MEDIAN_TITLE = 'Trung vị năng suất của những người cùng được chia';
export const BULK_SPEED_ESTIMATED_LABEL = 'Ước lượng';

// Khớp BE: ≤ 50 người mỗi lượt, phiếu Data ≤ 10.000 văn bản mới
export const BULK_ASSIGNEES_MAX = 50;
export const BULK_DATA_TICKET_MAX_DOCUMENTS = 10000;
export const BULK_PREVIEW_DEBOUNCE_MS = 400;
// Danh sách người chọn và nhóm: trần pageSize của BE
export const BULK_LIST_PAGE_SIZE = 200;
// Số token màu --app-person-* (người thứ 9 quay lại màu 1)
export const BULK_PERSON_COLOR_COUNT = 8;
// Đoạn thanh tỉ lệ hẹp hơn mức này chỉ để title, không in chữ (chữ bị cắt)
export const BULK_SPLIT_LABEL_MIN_PERCENT = 12;

// Mã lỗi BE (ErrorCodes) màn chia phiếu cần xử lý riêng
export const ASSIGNMENT_ERROR_CODE = {
    CONSTRUCTION_ERROR_QA_TICKET_TOO_LARGE: 329,
    CONSTRUCTION_ERROR_QA_SAME_AS_ENTRY: 331,
    OPERATION_ERROR_NOT_PROJECT_LEADER: 805,
    OPERATION_ERROR_ASSIGNEE_NOT_MEMBER: 811,
    OPERATION_ERROR_ASSIGNMENT_CONFLICT: 812,
    OPERATION_ERROR_ASSIGNMENT_NODE_EMPTY: 813,
    OPERATION_ERROR_TICKET_NOT_FOUND: 815,
    OPERATION_ERROR_TICKET_NOT_ACTIVE: 816,
    OPERATION_ERROR_NOTHING_TO_REVOKE: 817,
    OPERATION_ERROR_PROJECT_CLOSED: 818,
    OPERATION_ERROR_LEADER_FORBIDDEN_TARGET: 821,
    OPERATION_ERROR_NOTHING_TO_ASSIGN: 824,
    OPERATION_ERROR_TICKET_TOO_LARGE: 825,
    OPERATION_ERROR_BULK_PLAN_CHANGED: 827,
} as const;
