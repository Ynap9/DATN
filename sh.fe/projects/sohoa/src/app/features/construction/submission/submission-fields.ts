import { ISubmissionField } from '@/models/submission.model';

// Màn Nhập liệu / QA: import vừa xong có đổi ô nào của văn bản đang mở không (so dữ liệu từng trường theo Id trường)
export function isFieldDataChanged(previous: ISubmissionField[], current: ISubmissionField[]) {
    const previousData = new Map(previous.map((field) => [field.documentFieldId, field.data]));
    return previous.length !== current.length || current.some((field) => previousData.get(field.documentFieldId) !== field.data);
}

// Ô hai bên cùng sửa khác nhau khi lưu bị chặn vì văn bản vừa đổi
export interface IFieldMergeConflict {
    documentFieldId: number;
    name: string;
    base: string;
    mine: string;
    theirs: string;
}

export interface IFieldMergeResult {
    // Giá trị sau gộp của mọi trường bản mới; ô xung đột tạm lấy bản mình
    values: Record<number, string>;
    // Ô người khác vừa sửa mà mình không đụng, đã lấy bản người khác
    autoMergedFieldIds: number[];
    conflicts: IFieldMergeConflict[];
}

// Gộp ba bên theo từng ô: base = bản lúc mở, mine = giá trị đang có trên form (chỉ trường hiện), theirs = bản mới nhất từ BE.
// Trường không có trên form (ẩn) luôn lấy bản mới; null / undefined coi như ô trống, khác khoảng trắng đầu / cuối coi như bằng
export function mergeSubmissionFields(base: ISubmissionField[], mine: Record<number, string | null | undefined>, theirs: ISubmissionField[]): IFieldMergeResult {
    const baseById = new Map(base.map((field) => [field.documentFieldId, normalize(field.data)]));
    const result: IFieldMergeResult = { values: {}, autoMergedFieldIds: [], conflicts: [] };
    for (const field of theirs) {
        const id = field.documentFieldId;
        const theirsValue = normalize(field.data);
        if (!(id in mine)) {
            result.values[id] = theirsValue;
            continue;
        }
        const baseValue = baseById.get(id) ?? '';
        const mineValue = normalize(mine[id]);
        if (isSameValue(mineValue, baseValue)) {
            result.values[id] = theirsValue;
            if (!isSameValue(theirsValue, baseValue)) result.autoMergedFieldIds.push(id);
        } else if (isSameValue(theirsValue, baseValue) || isSameValue(theirsValue, mineValue)) {
            result.values[id] = mineValue;
        } else {
            result.values[id] = mineValue;
            result.conflicts.push({ documentFieldId: id, name: field.name, base: baseValue, mine: mineValue, theirs: theirsValue });
        }
    }
    return result;
}

function normalize(value: string | null | undefined) {
    return value ?? '';
}

// So như isEdited của màn Nhập liệu: chỉ khác khoảng trắng đầu / cuối không tính là sửa
function isSameValue(left: string, right: string) {
    return left.trim() === right.trim();
}
