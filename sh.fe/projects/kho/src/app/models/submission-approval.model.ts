import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingApproval extends IBaseRequestPaging {
    status?: number;
    year?: number;
}

export interface IViewApprovalRegistration {
    id: number;
    code?: string;
    agencyName: string;
    submissionNo?: number;
    dossierCount: number;
    passedCount: number;
    failedCount: number;
    status: number;
    statusName: string;
    receivedDate?: string;
    submittedForApprovalDate?: string;
    approvalDeadline?: string;
    isOverdue: boolean;
    decisionNo?: string;
    decisionDate?: string;
    approvedDate?: string;
}

export interface IApproveSubmission {
    decisionNo: string;
    decisionDate: string | null;
}

export interface IMinutesInputField {
    key: string;
    label: string;
    required: boolean;
    // Chưa lưu thì là giá trị hệ thống gợi ý
    value?: string;
    isSaved: boolean;
}

export interface IViewMinutes {
    id: number;
    kind: number;
    kindName: string;
    status: number;
    statusName: string;
    hasFile: boolean;
    hasSignedFile: boolean;
    hasAgencySignedFile: boolean;
    needAgencySign: boolean;
    signingBatchId?: number;
    signedByName?: string;
    signedDate?: string;
    agencySignedByName?: string;
    agencySignedDate?: string;
    modifiedDate?: string;
    fields: IMinutesInputField[];
}

export interface IViewAgencyMinutes {
    id: number;
    kind: number;
    kindName: string;
    status: number;
    statusName: string;
    needAgencySign: boolean;
    hasAgencySignedFile: boolean;
}

export interface IMinutesFileUrl {
    url: string;
    fileName: string;
}

// Kết quả phê duyệt cơ quan nộp thấy kèm ZIP hồ sơ không đạt; Sẵn sàng tải thì có link tạm
export interface IReturnZip {
    status: number;
    statusName: string;
    passedDossierCount: number;
    failedDossierCount: number;
    progress?: number;
    fileName?: string;
    totalSize?: number;
    downloadUrl?: string;
    errorMessage?: string;
}
