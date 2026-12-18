// Văn bản có tệp thuộc nhiều hồ sơ Đang lưu cùng phông (dấu ở tab Tài liệu)
export interface IDocumentFileFlag {
    documentId: number;
    // Văn bản này là bản ở hồ sơ gốc
    isOriginal: boolean;
    // Tệp đã có hồ sơ gốc
    hasOriginal: boolean;
}

export interface ISharedFile {
    fileName: string;
    sha256: string;
    items: ISharedFileItem[];
}

export interface ISharedFileItem {
    documentId: number;
    orderNo: number;
    dossierId: number;
    fileCode: string;
    title: string;
    fondsCode: string;
    // Ngày hồ sơ vào kho
    importedDate: string | null;
    isOriginal: boolean;
}

export interface ISetOriginalDocument {
    originalDocumentId: number;
    reason: string;
}
