import { buildPageRuleJson, emptyPageRule, getPageRuleError, parsePageRule } from './page-rule';

describe('page-rule', () => {
    it('mọi trang, không bỏ qua, mọi trường "all" thì không lưu gì', () => {
        expect(buildPageRuleJson(emptyPageRule(), { so_ky_hieu: 'all' })).toBeNull();
    });

    it('đọc rồi dựng lại giữ nguyên quy tắc', () => {
        const json = '{"first":3,"last":1,"ranges":["5-7","9"],"skipOver":20,"fields":{"nguoi_ky":"last"}}';
        const { form, scopes } = parsePageRule(json);

        expect(getPageRuleError(form)).toBeNull();
        expect(buildPageRuleJson(form, scopes)).toBe(json);
    });

    it('đổi sang Mọi trang thì bỏ first / last / ranges nhưng giữ skipOver', () => {
        const { form } = parsePageRule('{"first":3,"skipOver":10}');
        form.isSelecting = false;

        expect(buildPageRuleJson(form, {})).toBe('{"skipOver":10}');
    });

    it('báo lỗi dải trang ngược hoặc chưa chọn cách lấy trang', () => {
        const form = { ...emptyPageRule(), isSelecting: true };
        expect(getPageRuleError(form)).not.toBeNull();

        expect(getPageRuleError({ ...form, hasRanges: true, ranges: '7-5' })).not.toBeNull();
        expect(getPageRuleError({ ...form, hasRanges: true, ranges: '0' })).not.toBeNull();
        expect(getPageRuleError({ ...form, hasRanges: true, ranges: ' 5 - 7 , 9' })).toBeNull();
    });
});
