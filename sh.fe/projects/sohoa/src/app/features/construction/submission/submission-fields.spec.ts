import { ISubmissionField } from '@/models/submission.model';
import { mergeSubmissionFields } from './submission-fields';

function field(documentFieldId: number, data: string): ISubmissionField {
    return {
        documentFieldId,
        name: `Trường ${documentFieldId}`,
        field: `f${documentFieldId}`,
        fieldType: 'text',
        enumValues: null,
        isShow: true,
        isChargeable: true,
        orderListView: documentFieldId,
        isShowListView: true,
        width: null,
        submissionDataId: null,
        data,
        indexGoogleSheet: null,
    };
}

describe('mergeSubmissionFields', () => {
    it('mình không sửa thì lấy bản người khác và đánh dấu ô tự gộp', () => {
        const result = mergeSubmissionFields([field(1, 'a')], { 1: 'a' }, [field(1, 'b')]);
        expect(result.values[1]).toBe('b');
        expect(result.autoMergedFieldIds).toEqual([1]);
        expect(result.conflicts).toEqual([]);
    });

    it('hai bên không sửa thì giữ nguyên, không tính là ô tự gộp', () => {
        const result = mergeSubmissionFields([field(1, 'a')], { 1: 'a' }, [field(1, 'a')]);
        expect(result.values[1]).toBe('a');
        expect(result.autoMergedFieldIds).toEqual([]);
    });

    it('người khác không sửa thì giữ bản mình', () => {
        const result = mergeSubmissionFields([field(1, 'a')], { 1: 'x' }, [field(1, 'a')]);
        expect(result.values[1]).toBe('x');
        expect(result.conflicts).toEqual([]);
    });

    it('hai bên cùng sửa ra cùng giá trị thì giữ, không xung đột', () => {
        const result = mergeSubmissionFields([field(1, 'a')], { 1: 'x' }, [field(1, 'x')]);
        expect(result.values[1]).toBe('x');
        expect(result.conflicts).toEqual([]);
        expect(result.autoMergedFieldIds).toEqual([]);
    });

    it('hai bên cùng sửa khác nhau thì vào xung đột, tạm lấy bản mình', () => {
        const result = mergeSubmissionFields([field(1, 'a')], { 1: 'x' }, [field(1, 'y')]);
        expect(result.values[1]).toBe('x');
        expect(result.conflicts).toEqual([{ documentFieldId: 1, name: 'Trường 1', base: 'a', mine: 'x', theirs: 'y' }]);
    });

    it('trường ẩn (không có trên form) luôn lấy bản người khác', () => {
        const result = mergeSubmissionFields([field(1, 'a'), field(2, 'h')], { 1: 'a' }, [field(1, 'a'), field(2, 'k')]);
        expect(result.values[2]).toBe('k');
        expect(result.autoMergedFieldIds).toEqual([]);
    });

    it('chỉ khác khoảng trắng đầu / cuối coi như không sửa', () => {
        const result = mergeSubmissionFields([field(1, 'a')], { 1: ' a ' }, [field(1, 'b')]);
        expect(result.values[1]).toBe('b');
        expect(result.conflicts).toEqual([]);
    });

    it('null / undefined coi như ô trống', () => {
        const result = mergeSubmissionFields([field(1, '')], { 1: null }, [field(1, undefined as unknown as string)]);
        expect(result.values[1]).toBe('');
        expect(result.conflicts).toEqual([]);
        expect(result.autoMergedFieldIds).toEqual([]);
    });
});
