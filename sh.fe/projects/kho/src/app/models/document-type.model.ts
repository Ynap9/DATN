export interface IViewDocumentTypeListItem {
    id: number;
    code: string;
    name: string;
    tt05FieldCount: number;
    internalFieldCount: number;
    allowEditCount: number;
    searchableCount: number;
    // Văn bản của hồ sơ Đang lưu
    documentCount: number;
}

export interface IViewDocumentField {
    id: number;
    code: string;
    label: string;
    // 1 TT05, 2 nội bộ
    source: number;
    dataType: number | null;
    maxLength: number | null;
    codeGroup: string | null;
    requirement: number | null;
    allowEdit: boolean;
    showOnTable: boolean;
    searchable: boolean;
    sortOrder: number;
    // false: trường do gói quyết định (docId, typeName), không bật được "Cho sửa"
    canEditFlagAllowEdit: boolean;
}

export interface IViewDocumentTypeDetail {
    id: number;
    code: string;
    name: string;
    fields: IViewDocumentField[];
}

export interface IUpdateDocumentField {
    id: number;
    label: string;
    allowEdit: boolean;
    showOnTable: boolean;
    searchable: boolean;
    sortOrder: number;
}

export interface ISaveInternalField {
    code: string;
    label: string;
    dataType: number;
    maxLength: number | null;
    allowEdit: boolean;
    showOnTable: boolean;
    searchable: boolean;
}
