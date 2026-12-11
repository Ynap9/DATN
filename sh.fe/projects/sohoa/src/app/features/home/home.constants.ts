import { formatDate } from '@angular/common';
import { IFindDashboard, IViewDashboardDocuments } from '@/models/dashboard.model';
import { PROJECT_URL } from '@/shared/constants/project.constants';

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
export const DATE_PARAM_LOCALE = 'en-US';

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

// Màu ô icon của thẻ chỉ số theo token --app-<tone> / --app-<tone>-soft; neutral cho thẻ chưa có dữ liệu
export const HOME_ICON_TONE = {
    ACCENT: 'accent',
    BLUE: 'blue',
    GREEN: 'green',
    AMBER: 'amber',
    NEUTRAL: 'neutral',
} as const;

export type HomeIconTone = (typeof HOME_ICON_TONE)[keyof typeof HOME_ICON_TONE];

export interface IHomeAttentionItem {
    count: number;
    title: string;
    severity: HomeSeverity;
    note: string;
    // Không có link thì dòng chỉ báo số, không bấm được
    link?: string | (string | number)[];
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

// Danh sách có thứ hạng: số hạng đầu được tô màu
export const HOME_HIGHLIGHT_RANKS = 3;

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

// Tab của khối Token gọi API AI
export const HOME_TOKEN_TAB = {
    BY_DAY: 'byDay',
    BY_MODEL: 'byModel',
} as const;

export type HomeTokenTab = (typeof HOME_TOKEN_TAB)[keyof typeof HOME_TOKEN_TAB];

export const HOME_TOKEN_TAB_OPTIONS: { value: HomeTokenTab; label: string }[] = [
    { value: HOME_TOKEN_TAB.BY_DAY, label: 'Theo ngày' },
    { value: HOME_TOKEN_TAB.BY_MODEL, label: 'Theo mô hình' },
];

// Hai phần token, dùng chung cho cột chồng, thanh theo mô hình và chú giải; color là tên token --app-*
export const HOME_TOKEN_PART = {
    INPUT: { label: 'Token vào', legend: 'Vào', color: '--app-accent' },
    OUTPUT: { label: 'Token ra', legend: 'Ra', color: '--app-blue' },
} as const;

// Đường nhỏ trong thẻ: khung 96 x 30, mỗi điểm gộp 1 / 3 / 7 ngày theo khoảng 7 / 30 / 90 ngày
const SPARK_WIDTH = 96;
const SPARK_HEIGHT = 30;
export const SPARK_GROUP_DAYS: Record<HomeRange, number> = {
    [HOME_RANGE.DAYS_7]: 1,
    [HOME_RANGE.DAYS_30]: 3,
    [HOME_RANGE.DAYS_90]: 7,
};

// Đường SVG qua các điểm, co theo min / max; dưới 2 điểm thì không vẽ
export function buildSparkPath(values: number[]): string | null {
    if (values.length < 2) {
        return null;
    }
    const min = Math.min(...values);
    const spread = Math.max(...values) - min || 1;
    return values
        .map((value, index) => {
            const x = 2 + ((SPARK_WIDTH - 4) * index) / (values.length - 1);
            const y = SPARK_HEIGHT - 3 - ((SPARK_HEIGHT - 6) * (value - min)) / spread;
            return `${index ? 'L' : 'M'}${x.toFixed(1)} ${y.toFixed(1)}`;
        })
        .join(' ');
}

// Thời điểm lưu / chấm gần nhất: trong hôm nay chỉ ghi giờ
export function formatWorkedTime(value: string | null, now: Date): string {
    if (!value) {
        return '';
    }
    const date = new Date(value);
    const isToday = date.toDateString() === now.toDateString();
    return isToday ? `${formatDate(date, 'HH:mm', DATE_PARAM_LOCALE)} hôm nay` : formatDate(date, 'dd/MM HH:mm', DATE_PARAM_LOCALE);
}

// Số phiếu / đợt QA hiện ở trang chủ Nhập liệu / QA
export const HOME_TICKET_LIMIT = 3;

// Một phiếu / đợt QA: done / total vẽ thanh, link mở danh sách văn bản của cặp
export interface IHomeTicketItem {
    title: string;
    done: number;
    total: number;
    link: (string | number)[];
}

export const HOME_NO_PERMISSION_TEXT = 'Bạn chưa được cấp quyền xem mục này';

// Không còn tên lẫn tên đăng nhập = tài khoản đã bị xoá khỏi hệ thống (xoá mềm vẫn giữ tên)
export const DELETED_USER_LABEL = 'Tài khoản đã xoá';

// Vòng trạng thái văn bản: 4 nhóm cố định, thêm "Đã kiểm (không QA)" khi có
export function buildStatusParts(documents: IViewDashboardDocuments): IHomeDonutPart[] {
    return [
        { label: 'QA đạt', value: documents.qaPassed, color: '--app-accent' },
        { label: 'Chờ QA', value: documents.waitingQa, color: '--app-amber' },
        { label: 'Chưa kiểm', value: documents.notChecked, color: '--app-line-strong' },
        { label: 'Bị trả', value: documents.returned, color: '--app-red' },
        ...(documents.checkedNoQa > 0 ? [{ label: 'Đã kiểm (không QA)', value: documents.checkedNoQa, color: '--app-blue' }] : []),
    ];
}

// Danh sách văn bản của một cặp dự án · loại văn bản
export function pairListLink(projectId: number, documentTypeId: number): (string | number)[] {
    return [PROJECT_URL, projectId, 'metadata', documentTypeId];
}

// Màn Nhập liệu (screen 'check') hoặc màn QA ('qa') của một văn bản
export function submissionLink(ref: { projectId: number; documentTypeId: number; submissionId: number }, screen: 'check' | 'qa'): (string | number)[] {
    return [...pairListLink(ref.projectId, ref.documentTypeId), screen, ref.submissionId];
}
