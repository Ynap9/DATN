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
