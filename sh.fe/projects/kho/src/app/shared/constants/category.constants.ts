import { BadgeTone } from '@app/ui';

export const AGENCY_URL = '/kho/category/agency';

// Theo AgencyConst (BE)
export const AGENCY_STATUS = {
    ACTIVE: 1,
    INACTIVE: 2,
} as const;

export const AGENCY_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: AGENCY_STATUS.ACTIVE, label: 'Đang hoạt động', tone: 'green' },
    { value: AGENCY_STATUS.INACTIVE, label: 'Ngừng nộp', tone: 'gray' },
];

// Cùng biểu thức AgencyConst.CODE_PATTERN (BE) để báo sớm; BE vẫn kiểm lại
export const AGENCY_CODE_PATTERN = /^[A-Z0-9]+(\.[A-Z0-9]+)*$/;

export const AGENCY_MAX_LENGTH = {
    CODE: 50,
    NAME: 250,
    SHORT_NAME: 20,
    PARENT_NAME: 250,
    ADDRESS: 500,
    CONTACT_NAME: 100,
    PHONE: 20,
    EMAIL: 100,
    NOTE: 1000,
} as const;

export const FORM_TEMPLATE_URL = '/kho/category/form-template';

// Theo FormTemplateConst (BE)
export const FORM_TEMPLATE_SOURCE = {
    TT05: 1,
    KHO: 2,
} as const;

export const FORM_TEMPLATE_SOURCES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: FORM_TEMPLATE_SOURCE.TT05, label: 'Mẫu TT05', tone: 'blue' },
    { value: FORM_TEMPLATE_SOURCE.KHO, label: 'Kho soạn', tone: 'gray' },
];

export const FORM_TEMPLATE_MODULES: { value: string; label: string }[] = [
    { value: 'THU_NOP', label: 'Thu nộp' },
    { value: 'BAO_QUAN', label: 'Bảo quản' },
    { value: 'HUY', label: 'Huỷ' },
];

export const FORM_TEXT_MAX_LENGTH = 200;

export const DOCUMENT_TYPE_URL = '/kho/category/document-type';

// Theo DocumentTypeConst (BE)
export const DOCUMENT_FIELD_SOURCE = {
    TT05: 1,
    INTERNAL: 2,
} as const;

export const DOCUMENT_FIELD_SOURCES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: DOCUMENT_FIELD_SOURCE.TT05, label: 'TT05', tone: 'blue' },
    { value: DOCUMENT_FIELD_SOURCE.INTERNAL, label: 'Nội bộ', tone: 'gray' },
];

// Theo PackageSchemaFieldConst.DATA_TYPE_* (BE); trường nội bộ chỉ có Chuỗi / Số / Ngày
export const DOCUMENT_FIELD_DATA_TYPE = {
    TEXT: 1,
    NUMBER: 2,
    DATE: 3,
    BOOLEAN: 4,
} as const;

export const DOCUMENT_FIELD_DATA_TYPES: { value: number; label: string }[] = [
    { value: DOCUMENT_FIELD_DATA_TYPE.TEXT, label: 'Chuỗi' },
    { value: DOCUMENT_FIELD_DATA_TYPE.NUMBER, label: 'Số' },
    { value: DOCUMENT_FIELD_DATA_TYPE.DATE, label: 'Ngày' },
    { value: DOCUMENT_FIELD_DATA_TYPE.BOOLEAN, label: 'Có / không' },
];

export const DOCUMENT_INTERNAL_DATA_TYPES = DOCUMENT_FIELD_DATA_TYPES.filter((type) => type.value !== DOCUMENT_FIELD_DATA_TYPE.BOOLEAN);

// Cùng biểu thức DocumentTypeConst.FIELD_CODE_PATTERN (BE) để báo sớm; BE vẫn kiểm lại
export const DOCUMENT_FIELD_CODE_PATTERN = /^[a-z][A-Za-z0-9]{0,49}$/;

export const DOCUMENT_FIELD_MAX_LENGTH = {
    CODE: 50,
    LABEL: 200,
    TEXT: 4000,
} as const;

export const BUSINESS_RULE_URL = '/kho/category/business-rule';

// Theo BusinessRuleConst (BE); nhóm HOLIDAY là cài đặt sinh lịch, không hiện ở tab Hạn và giới hạn
export const BUSINESS_RULE_GROUPS: { value: string; label: string }[] = [
    { value: 'THU_NOP', label: 'Thu nộp' },
    { value: 'KHAI_THAC', label: 'Khai thác' },
    { value: 'HOI_DAP', label: 'Hỏi đáp' },
];

// Quy tắc là tỉ lệ (0, 1] thì nhập số thập phân; các quy tắc khác là số nguyên dương
export const BUSINESS_RULE_RATIO_CODES = ['QA_REJECT_THRESHOLD'];

export const BUSINESS_RULE_VALUE = {
    RATIO_MAX: 1,
    RATIO_FRACTION_DIGITS: 4,
    INTEGER_MIN: 1,
    INTEGER_MAX: 9999,
} as const;

// Theo HolidayConst (BE)
export const HOLIDAY_KIND = {
    HOLIDAY: 1,
    COMPENSATORY_OFF: 2,
    COMPENSATORY_WORK: 3,
} as const;

export const HOLIDAY_KINDS: { value: number; label: string; tone: BadgeTone }[] = [
    { value: HOLIDAY_KIND.HOLIDAY, label: 'Lễ', tone: 'red' },
    { value: HOLIDAY_KIND.COMPENSATORY_OFF, label: 'Nghỉ bù', tone: 'blue' },
    { value: HOLIDAY_KIND.COMPENSATORY_WORK, label: 'Làm bù', tone: 'gray' },
];

export const HOLIDAY_SOURCE = {
    AUTO: 1,
    EDITED: 2,
    MANUAL: 3,
} as const;

export const HOLIDAY_SOURCES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: HOLIDAY_SOURCE.AUTO, label: 'Tự sinh', tone: 'gray' },
    { value: HOLIDAY_SOURCE.EDITED, label: 'Sửa tay', tone: 'amber' },
    { value: HOLIDAY_SOURCE.MANUAL, label: 'Thêm tay', tone: 'blue' },
];

export const HOLIDAY_YEAR_STATUS = {
    DRAFT: 1,
    CONFIRMED: 2,
} as const;

export const HOLIDAY_YEAR_STATUSES: { value: number; label: string; tone: BadgeTone }[] = [
    { value: HOLIDAY_YEAR_STATUS.DRAFT, label: 'Dự kiến', tone: 'amber' },
    { value: HOLIDAY_YEAR_STATUS.CONFIRMED, label: 'Đã xác nhận', tone: 'green' },
];

export const HOLIDAY_CALENDAR_TYPE = {
    SOLAR: 1,
    LUNAR: 2,
} as const;

export const HOLIDAY_CALENDAR_TYPES: { value: number; label: string }[] = [
    { value: HOLIDAY_CALENDAR_TYPE.SOLAR, label: 'Dương' },
    { value: HOLIDAY_CALENDAR_TYPE.LUNAR, label: 'Âm' },
];

// Năm chọn được ở Lịch nghỉ: 2 năm trước tới năm sau (job ngày chạy hằng năm sinh lịch năm sau)
export const HOLIDAY_YEAR_RANGE = {
    BEFORE: 2,
    AFTER: 1,
} as const;

export const HOLIDAY_LIMIT = {
    NAME: 200,
    NOTE: 500,
    MIN_YEAR: 1900,
    MAX_YEAR: 2199,
    MONTHS: 12,
    LUNAR_MAX_DAY: 30,
    SOLAR_MAX_DAY: 31,
    MAX_DAY_COUNT: 30,
} as const;

// Ngày chạy sinh lịch hằng năm dạng dd/MM
export const HOLIDAY_RUN_DATE_PATTERN = /^(0[1-9]|[12][0-9]|3[01])\/(0[1-9]|1[0-2])$/;
