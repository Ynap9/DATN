export interface IUsageCopyDocument {
    id: number;
    docId: string;
    orderNo: number;
    subject: string | null;
}

export interface IUsageCopy {
    id: number;
    requestItemId: number | null;
    kind: number;
    kindName: string;
    dossierId: number | null;
    fileCode: string | null;
    documentId: number | null;
    docId: string | null;
    status: number;
    statusName: string;
    authNo: string | null;
    signingBatchId: number | null;
    signedByName: string | null;
    signedDate: string | null;
    issuedByName: string | null;
    issuedDate: string;
    downloadUntil: string | null;
    purgeDate: string | null;
    purgedDate: string | null;
    downloadCount: number;
    errorText: string | null;
    note: string | null;
    canOpen: boolean;
    documents: IUsageCopyDocument[];
}

export interface IUsageCopyTaskResult {
    backgroundTaskId: number;
}
