// Giá trị dạng như EAD: ngày dd/MM/yyyy, số nguyên, mã "01"; rỗng là bỏ giá trị
export interface IUpdateArchiveDossier {
    title: string;
    source: string;
    startDate: string;
    endDate: string;
    language: string;
    keyword: string;
    numberOfPaper: string;
    maintenance: string;
    mode: string;
    format: string;
    inforSign: string;
    confidenceLevel: string;
    paperFileCode: string;
    description: string;
    reason: string;
}

// Chỉ gửi trường đã đổi; gửi rỗng là xoá giá trị
export interface IUpdateArchiveDocument {
    values: Record<string, string>;
    reason: string;
}

export interface IArchiveEditChange {
    field: string;
    label: string;
    oldValue: string | null;
    newValue: string | null;
    // Chuỗi hiện: ngày dd/MM/yyyy, mã kèm tên "01 · Vĩnh viễn"
    oldText: string | null;
    newText: string | null;
}

// Hồ sơ Đang lưu cùng phông; nhóm đích là nhóm nhỏ nhất hoặc Chưa phân loại của phông đó
export interface IMoveArchiveDossierGroup {
    dossierIds: number[];
    targetGroupId: number;
    reason: string;
}

export interface IArchiveEditLog {
    // 0 với dòng Giá trị ban đầu
    id: number;
    kind: number;
    isInitial: boolean;
    note: string | null;
    changes: IArchiveEditChange[];
    reason: string | null;
    createdDate: string | null;
    createdByName: string | null;
    restoreOfId: number | null;
    canRestore: boolean;
}

export interface IArchiveRestorePreviewItem {
    field: string;
    label: string;
    current: string | null;
    afterRestore: string | null;
}

export interface IArchiveRebuildAip {
    backgroundTaskId: number;
}

export interface IArchiveDocumentForEdit {
    id: number;
    docId: string;
    orderNo: number;
    subject: string | null;
    dossierId: number;
    dossierFileCode: string;
    dossierStatus: number;
    fondsId: number;
    fondsCode: string;
    fondsName: string;
    groupPath: { id: number; name: string }[];
    documentTypeId: number;
    documentTypeCode: string;
    documentTypeName: string;
    // Vị trí "n / tổng" theo số thứ tự trong hồ sơ
    position: number;
    total: number;
    previousId: number | null;
    nextId: number | null;
    fileUrl: string;
    fileName: string;
    warning: string | null;
    editableCount: number;
    lockedCount: number;
    fields: IArchiveDocumentEditField[];
}

export interface IArchiveDocumentEditField {
    code: string;
    label: string;
    dataType: number;
    codeGroup: string | null;
    allowMultipleValues: boolean;
    maxLength: number | null;
    allowEdit: boolean;
    isRequired: boolean;
    // 1 TT05, 2 nội bộ
    source: number;
    value: string | null;
    codes: { code: string; name: string }[];
}
