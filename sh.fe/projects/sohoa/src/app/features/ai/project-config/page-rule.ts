import { PAGE_SCOPE } from '@/shared/constants/project-ai-config.constants';

export interface IPageRuleForm {
    // false = đọc mọi trang
    isSelecting: boolean;
    hasFirst: boolean;
    first: number | null;
    hasLast: boolean;
    last: number | null;
    hasRanges: boolean;
    ranges: string;
    hasSkipOver: boolean;
    skipOver: number | null;
}

export type FieldScopes = Record<string, string>;

interface IPageRuleJson {
    first?: number;
    last?: number;
    ranges?: string[];
    skipOver?: number;
    fields?: FieldScopes;
}

const RANGE_PATTERN = /^([1-9]\d*)(?:-([1-9]\d*))?$/;

export function emptyPageRule(): IPageRuleForm {
    return { isSelecting: false, hasFirst: false, first: 1, hasLast: false, last: 1, hasRanges: false, ranges: '', hasSkipOver: false, skipOver: 20 };
}

export function parsePageRule(json: string | null): { form: IPageRuleForm; scopes: FieldScopes } {
    const form = emptyPageRule();
    const rule: IPageRuleJson = json ? JSON.parse(json) : {};
    form.hasFirst = rule.first != null;
    form.first = rule.first ?? form.first;
    form.hasLast = rule.last != null;
    form.last = rule.last ?? form.last;
    form.hasRanges = !!rule.ranges?.length;
    form.ranges = rule.ranges?.join(', ') ?? '';
    form.hasSkipOver = rule.skipOver != null;
    form.skipOver = rule.skipOver ?? form.skipOver;
    form.isSelecting = form.hasFirst || form.hasLast || form.hasRanges;
    return { form, scopes: rule.fields ?? {} };
}

function splitRanges(text: string) {
    return text
        .split(',')
        .map((item) => item.replace(/\s/g, ''))
        .filter((item) => item);
}

// Trả câu báo lỗi của phần chọn trang, hợp lệ thì null
export function getPageRuleError(form: IPageRuleForm): string | null {
    if (form.isSelecting) {
        if (!form.hasFirst && !form.hasLast && !form.hasRanges) return 'Chọn ít nhất một cách lấy trang, hoặc đổi sang Mọi trang';
        if (form.hasFirst && !form.first) return 'Nhập số trang đầu cần lấy';
        if (form.hasLast && !form.last) return 'Nhập số trang cuối cần lấy';
        if (form.hasRanges) {
            const ranges = splitRanges(form.ranges);
            const isValid = ranges.every((range) => {
                const match = RANGE_PATTERN.exec(range);
                return !!match && (!match[2] || Number(match[1]) <= Number(match[2]));
            });
            if (!ranges.length || !isValid) return 'Dải trang viết dạng 5-7, 9';
        }
    }
    if (form.hasSkipOver && !form.skipOver) return 'Nhập số trang tối đa trước khi bỏ qua';
    return null;
}

// Chỉ ghi phần đang bật; "all" là mặc định của BE nên không ghi vào fields. Không có gì thì null
export function buildPageRuleJson(form: IPageRuleForm, scopes: FieldScopes): string | null {
    const rule: IPageRuleJson = {};
    if (form.isSelecting) {
        if (form.hasFirst) rule.first = form.first!;
        if (form.hasLast) rule.last = form.last!;
        if (form.hasRanges) rule.ranges = splitRanges(form.ranges);
    }
    if (form.hasSkipOver) rule.skipOver = form.skipOver!;
    const fields = Object.fromEntries(Object.entries(scopes).filter(([, scope]) => scope !== PAGE_SCOPE.ALL));
    if (Object.keys(fields).length) rule.fields = fields;
    return Object.keys(rule).length ? JSON.stringify(rule) : null;
}
