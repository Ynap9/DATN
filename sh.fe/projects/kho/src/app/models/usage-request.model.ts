import { IBaseRequestPaging } from '@app/ui';

export interface IUsageRequest {
    id: number;
    code: string;
    kind: number;
    kindName: string;
    readerName: string | null;
    status: number;
    statusName: string;
    receivedDate: string;
    deadline: string;
    isOverdue: boolean;
    itemCount: number;
    atStateCount: number;
    pendingBatchNo: number | null;
}

export interface IUsageRequestItem {
    id: number;
    dossierId: number;
    fileCode: string;
    dossierTitle: string;
    documentId: number | null;
    docId: string | null;
    fromPage: number | null;
    toPage: number | null;
    copyFormat: number | null;
    copyFormatName: string | null;
    authType: number | null;
    authTypeName: string | null;
    isConditional: boolean;
    status: number;
    statusName: string;
    reviewOpinion: string | null;
    rejectReason: string | null;
    reviewedByName: string | null;
    reviewedDate: string | null;
    stateSubmittedDate: string | null;
    stateOpinion: string | null;
    stateByName: string | null;
    stateDate: string | null;
    batchNo: number | null;
    approvedDate: string | null;
    isGranted: boolean | null;
}

export interface IUsageRequestHistory {
    fromStatus: number | null;
    fromStatusName: string | null;
    toStatus: number;
    toStatusName: string;
    note: string | null;
    createdByName: string | null;
    createdDate: string;
}

export interface IUsageInfoCatalogField {
    code: string;
    name: string;
}

export interface IUsageInfoExtraFile {
    objectKey: string;
    fileName: string;
}

export interface IUsageRequestDetail extends IUsageRequest {
    readerUserId: string;
    readerEmail: string | null;
    purpose: string;
    researchTopic: string | null;
    deliveryMethod: number;
    deliveryMethodName: string;
    deliveryAddress: string | null;
    evidenceFileName: string | null;
    readUntil: string | null;
    paidConfirmedByName: string | null;
    paidConfirmedDate: string | null;
    infoForm: number | null;
    infoFormName: string | null;
    infoTopic: string | null;
    infoDescription: string | null;
    catalogFields: IUsageInfoCatalogField[];
    requiresSigning: boolean;
    resultFileName: string | null;
    resultExtras: IUsageInfoExtraFile[];
    resultNote: string | null;
    resultApprovedByName: string | null;
    resultApprovedDate: string | null;
    resultSigningBatchId: number | null;
    isResultSigned: boolean;
    items: IUsageRequestItem[];
    histories: IUsageRequestHistory[];
}

export interface IFindPagingMyUsageRequest extends IBaseRequestPaging {
    status?: number;
}

export interface IFindPagingUsageRequest extends IBaseRequestPaging {
    status?: number;
    kind?: number;
    isOverdue?: boolean;
    waitingApproval?: boolean;
}

export interface IFindPagingStateUsageRequest extends IBaseRequestPaging {
    pending?: boolean;
}

export interface ICreateUsageRequestItem {
    dossierId?: number;
    documentId?: number;
    fromPage?: number | null;
    toPage?: number | null;
    copyFormat?: number;
    authType?: number;
}

export interface ICreateUsageRequest {
    kind: number;
    purpose: string;
    researchTopic: string | null;
    deliveryMethod: number;
    deliveryAddress: string | null;
    evidence: File | null;
    items: ICreateUsageRequestItem[];
}

export interface ICreateUsageRequestResult {
    id: number;
    code: string;
    deadline: string;
}

export interface IReviewUsageRequestItem {
    itemId: number;
    agree: boolean;
    opinion: string | null;
    rejectReason: string | null;
}

export interface IStateReviewUsageRequest {
    items: { itemId: number; agree: boolean; opinion: string | null }[];
    generalAgree: boolean | null;
    generalOpinion: string | null;
}

export interface ICreateUsageInfoRequest {
    infoForm: number;
    topic: string;
    description: string | null;
    purpose: string;
    deliveryMethod: number;
    deliveryAddress: string | null;
    catalogFields: string[];
    dossierIds: number[];
}

export interface IUsageInfoCatalogOptions {
    maxFields: number;
    fields: IUsageInfoCatalogField[];
}

export interface IReviewUsageInfoResult {
    status: number;
    stateSubmittedCount: number;
}

export interface IApproveUsageInfoResult {
    status: number;
    signingBatchId: number | null;
}

// Dòng trong giỏ phiếu đang lập: phiếu đọc theo hồ sơ, phiếu sao theo văn bản
export interface IUsageCartItem {
    dossierId: number;
    fileCode: string;
    title: string;
    documentId?: number;
    docId?: string;
    subject?: string;
    numberOfPage?: number | null;
}

export interface IUsageCart {
    read: IUsageCartItem[];
    copy: IUsageCartItem[];
}
