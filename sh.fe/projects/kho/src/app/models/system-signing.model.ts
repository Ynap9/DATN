export interface IAccessionSigningSummary {
    accessionId: number;
    accessionNo: number | null;
    documentCount: number;
    openSigningBatchId: number | null;
}

export interface ICreateAccessionSigningBatch {
    accessionId: number;
    templateId: number;
    requestId: string;
}

export interface ICreateAccessionSigningBatchResult {
    signingBatchId: number;
    backgroundTaskId: number;
}
