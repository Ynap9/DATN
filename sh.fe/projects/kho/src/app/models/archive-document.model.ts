export interface ISearchArchiveDocument {
    fondsId?: number | null;
    groupId?: number | null;
    documentTypeId?: number | null;
    keyword?: string;
    conditions: IArchiveDocumentCondition[];
    pageNumber: number;
    pageSize: number;
}

// Một điều kiện lọc theo trường; ngày gửi dạng dd/MM/yyyy
export interface IArchiveDocumentCondition {
    fieldCode: string;
    operator: string;
    value?: string | null;
    from?: string | null;
    to?: string | null;
}

export interface IArchiveDocumentSearchResult {
    columns: { code: string; label: string }[];
    rows: IArchiveDocumentRow[];
    totalItems: number;
}

export interface IArchiveDocumentRow {
    id: number;
    dossierId: number;
    // Mã cột → giá trị hiển thị
    values: Record<string, string | null>;
}

export interface IArchiveFilterField {
    code: string;
    label: string;
    dataType: number;
    codeGroup: string | null;
    codes: { code: string; name: string }[];
}

export interface IArchiveDocumentType {
    id: number;
    code: string;
    name: string;
}
