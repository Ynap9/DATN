import { IBaseRequestPaging } from '@/shared/models/request-paging.base.models';

export interface IFindPagingSigningBatch extends IBaseRequestPaging {
    status?: number;
    fromDate?: string;
    toDate?: string;
    createdBy?: string;
}

export interface IListSigningBatch {
    id: number;
    signedFolderName: string | null;
    templateId: number;
    templateName: string | null;
    projectName: string | null;
    certificateSubject: string | null;
    status: number;
    totalFiles: number;
    signedFiles: number;
    failedFiles: number;
    startedAt: string | null;
    finishedAt: string | null;
    createdDate: string | null;
    createdByName: string | null;
}

export interface IViewSigningBatchZipJob {
    jobId: string;
    status: number;
    fileName: string;
    downloadUrl: string | null;
    errorMessage: string | null;
}

export interface ICreateSigningBatch {
    templateId: number;
    signedFolderName: string | null;
}

export interface ICreateProjectSigningBatch {
    projectId: number;
    templateId: number;
    signedFolderName: string | null;
}

export interface ISignableProject {
    projectId: number;
    name: string;
    status: number;
    isQaEnabled: boolean;
    totalDocuments: number;
    signedDocuments: number;
    pendingDocuments: number;
    pendingFiles: number;
    notReadyDocuments: number;
}

export interface ISkippedSigningFile {
    fileName: string;
    reason: string;
}

export interface IViewSigningBatch {
    id: number;
    templateId: number;
    projectId: number | null;
    projectName: string | null;
    signedFolderName: string | null;
    certificateThumbprint: string | null;
    certificateSerialNumber: string | null;
    certificateSubject: string | null;
    certificateIssuer: string | null;
    status: number;
    totalFiles: number;
    signedFiles: number;
    failedFiles: number;
    stopReason: string | null;
    startedAt: string | null;
    finishedAt: string | null;
    createdDate: string | null;
    skippedFiles: ISkippedSigningFile[];
}

export interface IViewSigningBatchFile {
    id: number;
    order: number;
    fileName: string;
    status: number;
    errorMessage: string | null;
    signedAt: string | null;
    timestampedAt: string | null;
    padesLevel: string | null;
    sourceSha256: string | null;
    signedSha256: string | null;
    ocspProducedAt: string | null;
    isSignatureValid: boolean | null;
    signatureValidationMessage: string | null;
}

export interface ISigningBatchProgress {
    id: number;
    status: number;
    totalFiles: number;
    signedFiles: number;
    failedFiles: number;
    stopReason: string | null;
    isRunning: boolean;
}

export interface IOpenSessionSigningBatch {
    certificateBase64: string;
    isOwnerConfirmed: boolean;
}

export interface ISignatureRequest {
    requestId: string;
    dataBase64: string;
}

export interface ISignatureResult {
    requestId: string;
    signatureBase64: string | null;
    error: string | null;
    isSessionLost: boolean;
}
