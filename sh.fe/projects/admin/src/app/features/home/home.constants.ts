import { formatDate } from '@angular/common';
import { IFindDashboard } from '@/models/dashboard.model';

export const HOME_RANGE = {
    DAYS_7: '7',
    DAYS_30: '30',
    DAYS_90: '90',
} as const;

export type HomeRange = (typeof HOME_RANGE)[keyof typeof HOME_RANGE];

export const HOME_RANGE_OPTIONS: { value: HomeRange; label: string }[] = [
    { value: HOME_RANGE.DAYS_7, label: '7 ngày' },
    { value: HOME_RANGE.DAYS_30, label: '30 ngày' },
    { value: HOME_RANGE.DAYS_90, label: '90 ngày' },
];

export const DEFAULT_HOME_RANGE: HomeRange = HOME_RANGE.DAYS_30;

// Định dạng ngày gửi BE; chỉ gồm số nên không phụ thuộc locale
const DATE_PARAM_FORMAT = 'yyyy-MM-dd';
const DATE_PARAM_LOCALE = 'en-US';

// Giá trị ?range= không hợp lệ thì về mặc định
export function parseHomeRange(value: string | null): HomeRange {
    return HOME_RANGE_OPTIONS.find((option) => option.value === value)?.value ?? DEFAULT_HOME_RANGE;
}

// Khoảng gửi BE gồm cả hai đầu, kết thúc hôm nay theo lịch địa phương
export function buildHomeRange(range: HomeRange, today: Date): IFindDashboard {
    const toDate = new Date(today.getFullYear(), today.getMonth(), today.getDate());
    const fromDate = new Date(toDate.getFullYear(), toDate.getMonth(), toDate.getDate() - (Number(range) - 1));
    return {
        fromDate: formatDate(fromDate, DATE_PARAM_FORMAT, DATE_PARAM_LOCALE),
        toDate: formatDate(toDate, DATE_PARAM_FORMAT, DATE_PARAM_LOCALE),
    };
}

// Mức của một dòng "Cần chú ý": Khẩn đỏ, Cần xử lý vàng, Theo dõi xanh
export const HOME_SEVERITY = {
    URGENT: 'urgent',
    ACTION: 'action',
    WATCH: 'watch',
} as const;

export type HomeSeverity = (typeof HOME_SEVERITY)[keyof typeof HOME_SEVERITY];

export const HOME_SEVERITY_LABEL: Record<HomeSeverity, string> = {
    [HOME_SEVERITY.URGENT]: 'Khẩn',
    [HOME_SEVERITY.ACTION]: 'Cần xử lý',
    [HOME_SEVERITY.WATCH]: 'Theo dõi',
};

export interface IHomeAttentionItem {
    count: number;
    title: string;
    severity: HomeSeverity;
    note: string;
    link: string;
}

// color là tên token --app-*
export interface IHomeDonutPart {
    label: string;
    value: number;
    color: string;
}

export interface IHomeBarItem {
    label: string;
    value: number;
}

// Một dãy của biểu đồ theo ngày, data cùng thứ tự với dates; color là tên token --app-*
export interface IHomeChartSeries {
    label: string;
    data: number[];
    color: string;
    type: 'bar' | 'line';
}

// Chế độ của khối Tiến độ và sản lượng
export const HOME_FLOW_MODE = {
    CUMULATIVE: 'cumulative',
    OUTPUT: 'output',
} as const;

export type HomeFlowMode = (typeof HOME_FLOW_MODE)[keyof typeof HOME_FLOW_MODE];

export const HOME_FLOW_MODE_OPTIONS: { value: HomeFlowMode; label: string }[] = [
    { value: HOME_FLOW_MODE.CUMULATIVE, label: 'Luỹ kế' },
    { value: HOME_FLOW_MODE.OUTPUT, label: 'Sản lượng' },
];
