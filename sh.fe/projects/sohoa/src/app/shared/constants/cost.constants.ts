import { MEMBER_ROLE } from './project-member.constants';

export const COST_URL = '/sohoa/operation/cost';

export const COST_TAB = {
    PROJECT: 'project',
    USER: 'user',
} as const;

export type CostTab = (typeof COST_TAB)[keyof typeof COST_TAB];

export const COST_TAB_LABELS: Record<CostTab, string> = {
    [COST_TAB.PROJECT]: 'Theo dự án',
    [COST_TAB.USER]: 'Theo người',
};

// Màn Chi phí chỉ có Data / QA (Leader không có dòng tiền công); bỏ trống = cả hai
export const COST_ROLE_OPTIONS = [
    { value: MEMBER_ROLE.DATA, label: 'Data' },
    { value: MEMBER_ROLE.QA, label: 'QA' },
];

export const COST_PAGE_SIZE = 25;

export const COST_PAGE_SIZE_OPTIONS = [10, 25, 50, 100];
