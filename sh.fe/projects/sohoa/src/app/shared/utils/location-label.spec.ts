import { withLocationPrefix } from './location-label';

describe('withLocationPrefix', () => {
    it('thêm tiền tố khi tên chưa có', () => {
        expect(withLocationPrefix('Hộp', '1', ['hộp'])).toBe('Hộp 1');
    });

    it('giữ nguyên tên đã có tiền tố, không phân biệt hoa thường', () => {
        expect(withLocationPrefix('Hộp', 'Hộp 1', ['hộp'])).toBe('Hộp 1');
        expect(withLocationPrefix('Hộp', 'hộp 2', ['hộp'])).toBe('hộp 2');
        expect(withLocationPrefix('Hồ sơ', 'HS 114', ['hồ sơ', 'hs'])).toBe('HS 114');
    });

    it('rỗng / chỉ khoảng trắng / null ra chuỗi rỗng', () => {
        expect(withLocationPrefix('Hộp', '', ['hộp'])).toBe('');
        expect(withLocationPrefix('Hộp', '  ', ['hộp'])).toBe('');
        expect(withLocationPrefix('Hộp', null, ['hộp'])).toBe('');
    });
});
