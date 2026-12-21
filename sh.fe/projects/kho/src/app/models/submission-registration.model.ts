import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingRegistration extends IBaseRequestPaging {
    status?: number;
    agencyId?: number;
    year?: number;
}

export interface IViewRegistration {
    id: number;
    code?: string;
    agencyId: number;
    agencyName: string;
    fondsId?: number;
    fondsName?: string;
    proposedFondsName?: string;
    catalogType: number;
    catalogTypeName: string;
    catalogItemCount: number;
    status: number;
    statusName: string;
    responseDeadline?: string;
    isOverdue: boolean;
    firstSubmittedDate?: string;
    createdDate?: string;
}

export interface ISaveRegistration {
    submissionSymbol: string | null;
    fondsId: number | null;
    proposedFondsName: string | null;
    paperStatus: number | null;
    paperNote: string | null;
    contentSummary: string | null;
    totalSize: number | null;
    catalogType: number | null;
    expectedSubmitDate: string | null;
    submitMethod: number | null;
    contactName: string | null;
    contactTitle: string | null;
    contactPhone: string | null;
    contactEmail: string | null;
    specialNote: string | null;
    classificationType: number | null;
    currentArchiveYear: number | null;
    digitizationProject: string | null;
}

export interface ICatalogItem {
    id?: number;
    orderNo?: number;
    code: string;
    title: string;
    startDate?: string | null;
    endDate?: string | null;
    pageCount?: number | null;
    accessMode?: string | null;
    source?: string | null;
    documentCount?: number | null;
    note?: string | null;
    reviewComment?: string | null;
}

export interface IStatusHistory {
    createdDate: string;
    fromStatus?: number;
    fromStatusName?: string;
    toStatus: number;
    toStatusName: string;
    userName?: string;
    note?: string;
}

export interface IRegistrationDetail {
    id: number;
    code?: string;
    year?: number;
    submissionSymbol?: string;
    agencyId: number;
    agencyCode: string;
    agencyName: string;
    submissionNo?: number;
    fondsId?: number;
    fondsCode?: string;
    fondsName?: string;
    proposedFondsName?: string;
    paperStatus?: number;
    paperNote?: string;
    contentSummary: string;
    totalItemCount: number;
    totalPageCount?: number;
    totalSize?: number;
    catalogType: number;
    catalogTypeName: string;
    packageType: string;
    expectedSubmitDate?: string;
    submitMethod?: number;
    contactName?: string;
    contactTitle?: string;
    contactPhone?: string;
    contactEmail?: string;
    specialNote?: string;
    classificationType?: number;
    currentArchiveYear: number;
    digitizationProject?: string;
    requestLetterFileName?: string;
    requestLetterUrl?: string;
    status: number;
    statusName: string;
    firstSubmittedDate?: string;
    responseDeadline?: string;
    isOverdue: boolean;
    lateRegistration: boolean;
    lateWarning?: string;
    reviewNote?: string;
    agreedRequirement?: string;
    agreedMethod?: string;
    agreedFromDate?: string;
    agreedToDate?: string;
    rejectReason?: number;
    rejectReasonName?: string;
    rejectNote?: string;
    reviewedDate?: string;
    decisionNo?: string;
    decisionDate?: string;
    createdDate?: string;
    canEdit: boolean;
    canSubmit: boolean;
    canDelete: boolean;
    canReview: boolean;
    catalogItems: ICatalogItem[];
    histories: IStatusHistory[];
}

export interface ISubmitRegistrationResult {
    code: string;
    warning?: string;
}

export interface IAgreeRegistration {
    fondsId: number | null;
    agreedRequirement: string | null;
    agreedMethod: string | null;
    agreedFromDate: string | null;
    agreedToDate: string | null;
}

export interface IRejectRegistration {
    reason: number | null;
    note: string | null;
}

export interface IRegistrationFonds {
    id: number;
    code: string;
    name: string;
    classificationType?: number;
}

export interface IRegistrationAgency {
    id: number;
    code: string;
    name: string;
    shortName: string;
}

export interface IRegistrationAgencyOption {
    id: number;
    name: string;
}

// Phần viên chức nhập của Biên bản thu nộp (nộp trực tiếp)
export interface ISaveHandover {
    symbolNo: string | null;
    placeName: string | null;
    handoverTime: string | null;
    deviceCount: number | null;
    deviceDescription: string | null;
    deliveredBy: string | null;
    receivedBy: string | null;
    note: string | null;
}

// Biên bản thu nộp: phần tự điền + phần đã lưu
export interface IHandover {
    registrationCode: string | null;
    agencyCode: string;
    agencyName: string;
    submissionNo: number | null;
    catalogCount: number;
    receivedCount: number;
    totalSize: number;
    totalSizeText: string;
    hasPassedPackage: boolean;
    saved: ISaveHandover | null;
}
