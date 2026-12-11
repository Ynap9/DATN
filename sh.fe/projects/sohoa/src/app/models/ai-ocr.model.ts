export interface IAiOcrResult {
    ok: boolean;
    values: Record<string, string>;
    missing: string[];
    pageCount: number;
    pagesSent: number[];
    tokens: { input: number; output: number };
    elapsedMs: number;
    attempts: number;
    errorCode: string | null;
    errorMessage: string | null;
    warnings: string[];
}

export interface IRunProjectAiOcr {
    requestId: string;
    editedMode: string | null;
}

export interface IAiOcrDocumentTypeSummary {
    documentTypeId: number;
    documentTypeName: string;
    submissionCount: number;
    editedCount: number;
    skipReason: string | null;
}

// needsConfirmation = có văn bản đã sửa mà chưa chọn cách xử lý, chưa tạo tác vụ
export interface IViewRunProjectAiOcr {
    backgroundTaskId: number | null;
    needsConfirmation: boolean;
    editedMode: string | null;
    submissionCount: number;
    editedCount: number;
    signedCount: number;
    documentTypes: IAiOcrDocumentTypeSummary[];
}
