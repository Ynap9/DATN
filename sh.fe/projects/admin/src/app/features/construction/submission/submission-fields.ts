import { ISubmissionField } from '@/models/submission.model';

// Màn Nhập liệu / QA: import vừa xong có đổi ô nào của văn bản đang mở không (so dữ liệu từng trường theo Id trường)
export function isFieldDataChanged(previous: ISubmissionField[], current: ISubmissionField[]) {
    const previousData = new Map(previous.map((field) => [field.documentFieldId, field.data]));
    return previous.length !== current.length || current.some((field) => previousData.get(field.documentFieldId) !== field.data);
}
