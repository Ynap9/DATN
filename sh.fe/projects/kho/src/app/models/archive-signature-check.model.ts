import { IBaseRequestPaging } from '@app/ui';

// Lượt kiểm chữ ký là một tác vụ nền: status theo BACKGROUND_TASK_STATUS
export interface IArchiveSignatureCheckRun {
    backgroundTaskId: number;
    status: number;
    progress: number;
    progressText: string | null;
    errorMessage: string | null;
    isScheduled: boolean;
    createdByName: string | null;
    createdDate: string;
    startedDate: string | null;
    finishedDate: string | null;
    documentCount: number;
    counts: IArchiveSignatureCheckCount[];
}

export interface IArchiveSignatureCheckCount {
    status: number;
    statusName: string;
    count: number;
}

// Tham số status lặp lại để lọc nhiều trạng thái
export interface IFindPagingArchiveSignatureCheckItem extends IBaseRequestPaging {
    status?: number[];
    fondsId?: number;
}

export interface IArchiveSignatureCheckItem {
    id: number;
    dossierId: number;
    fileCode: string;
    fondsId: number;
    fondsCode: string | null;
    documentId: number;
    docId: string;
    subject: string | null;
    fileName: string;
    isArchived: boolean;
    // Lô ký chưa xong đang giữ văn bản
    openBatch: IArchiveSignatureCheckOpenBatch | null;
    // Lần ký gần nhất nếu ký sau lượt kiểm này
    signedDate: string | null;
    signatureIndex: number | null;
    signerName: string | null;
    serialNumber: string | null;
    issuer: string | null;
    certificateNotAfterUtc: string | null;
    status: number;
    statusName: string;
    message: string | null;
    checkedDate: string;
}

export interface IArchiveSignatureCheckOpenBatch {
    signingBatchId: number;
    createdByName: string | null;
    isOwner: boolean;
}

export interface IStartArchiveTimestamp {
    requestId: string;
    documentIds: number[];
}

// versionId null là phiên bản hiện hành: mở bằng link tệp của văn bản
export interface IArchiveDocumentVersion {
    versionId: number | null;
    versionNo: number;
    isCurrent: boolean;
    reason: number | null;
    reasonName: string | null;
    createdDate: string | null;
    createdByName: string | null;
    fileSize: number;
    sha256: string;
}
