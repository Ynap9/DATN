import { IBaseRequestPaging } from '@app/ui';

export interface IIntegrityCheckPlan {
    id: number;
    year: number;
    fondsCount: number;
    createdByName: string | null;
    createdDate: string | null;
}

export interface IIntegrityCheckPlanDetail {
    id: number;
    year: number;
    fondsIds: number[];
    note: string | null;
    createdByName: string | null;
    createdDate: string | null;
}

export interface ISaveIntegrityCheckPlan {
    id: number | null;
    year: number;
    fondsIds: number[];
    note: string | null;
}

export interface IFondsCheckStatus {
    fondsId: number;
    fondsCode: string;
    fondsName: string;
    dossierCount: number;
    lastCheckedDate: string | null;
    isOverdue: boolean;
}

export interface IStartIntegrityCheckRun {
    planId: number;
    fondsId: number;
    device: string;
    requestId: string;
}

export interface IFindPagingIntegrityCheckRun extends IBaseRequestPaging {
    year?: number;
    fondsId?: number;
}

export interface IIntegrityCheckRun {
    id: number;
    year: number;
    fondsId: number;
    fondsCode: string;
    fondsName: string;
    device: string;
    status: number;
    statusName: string;
    backgroundTaskId: number | null;
    startedDate: string | null;
    finishedDate: string | null;
    dossierCount: number;
    documentCount: number;
    errorCount: number;
    createdByName: string | null;
}

export interface IIntegrityCheckRunDetail extends IIntegrityCheckRun {
    planId: number;
    proposal: string | null;
    pendingErrorCount: number;
}

export interface IFindPagingIntegrityCheckError extends IBaseRequestPaging {
    kind?: number;
    fixStatus?: number;
}

export interface IIntegrityCheckError {
    id: number;
    dossierId: number;
    fileCode: string;
    documentId: number | null;
    kind: number;
    kindName: string;
    fileName: string | null;
    objectKey: string | null;
    message: string;
    fixStatus: number;
    fixStatusName: string;
    fixNote: string | null;
    fixedByName: string | null;
    fixedDate: string | null;
}
