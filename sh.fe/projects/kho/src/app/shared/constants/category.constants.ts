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
