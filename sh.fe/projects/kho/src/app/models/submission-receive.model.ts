import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingReceive extends IBaseRequestPaging {
    status?: number;
}

export interface IViewReceiveRegistration {
    id: number;
    code?: string;
    agencyName: string;
    submissionNo?: number;
    // Hồ sơ Chờ duyệt đã đưa vào hệ thống
    dossierCount: number;
    status: number;
    statusName: string;
    approvalDeadline?: string;
    isOverdue: boolean;
    // Lúc đăng ký sang Chờ tiếp nhận (nộp đủ gói)
    completedDate?: string;
}

// 10 thông tin TT05 Đ23.1 + số đếm xử lý nghiệp vụ
export interface IReceiveSummary {
    id: number;
    code?: string;
    agencyCode: string;
    agencyName: string;
    packageCount: number;
    catalogCount: number;
    approvedBeforeCount: number;
    receivedIntoSystemCount: number;
    totalSize: number;
    totalSizeText: string;
    submissionNo?: number;
    receivedDate?: string;
    status: number;
    statusName: string;
    approvalDeadline?: string;
    isOverdue: boolean;
    submittedForApprovalDate?: string;
    passedCount: number;
    failedCount: number;
    unreviewedCount: number;
    undecidedDuplicateCount: number;
    decidedDuplicateCount: number;
}

export interface IViewReceiveDossier {
    id: number;
    fileCode: string;
    title: string;
    documentCount: number;
    isDuplicate: boolean;
    duplicateDecision?: number;
    duplicateDecisionName?: string;
    warnings: string[];
    passedDocumentCount: number;
    failedDocumentCount: number;
    unreviewedDocumentCount: number;
    dossierFailed: boolean;
    dossierReason?: string;
    // REVIEW_RESULT; null khi chưa đánh giá xong
    result?: number;
    resultName?: string;
}

export interface IViewReceiveDocument {
    id: number;
    docId: string;
    orderNo: number;
    subject?: string;
    numberOfPage?: string;
    warnings: string[];
    result?: number;
    reason?: string;
}

export interface IReviewDocument {
    documentId: number;
    result: number;
    reason: string | null;
}

export interface IReviewDossier {
    failed: boolean;
    reason: string | null;
}

export interface ISaveProcessReport {
    symbolNo: string | null;
    placeName: string | null;
    agencyProposal: string | null;
    approverProposal: string | null;
}

export interface IProcessReportFailed {
    orderNo: number;
    fileCode: string;
    title: string;
    reason: string;
}

export interface IProcessReport {
    registrationCode?: string;
    agencyName: string;
    submissionNo?: number;
    proposedCount: number;
    passedCount: number;
    failedCount: number;
    failedItems: IProcessReportFailed[];
    saved?: ISaveProcessReport;
}
