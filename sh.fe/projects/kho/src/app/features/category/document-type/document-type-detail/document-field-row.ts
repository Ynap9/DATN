import { IViewDocumentField } from '@/models/document-type.model';

// Dòng bảng trường: readOnly khi người xem không có quyền sửa loại văn bản
export type DocumentFieldRow = IViewDocumentField & { typeText: string; readOnly: boolean };
