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
