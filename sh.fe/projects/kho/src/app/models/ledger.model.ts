export interface IReaderLedger {
    id: number;
    reviewedDate: string | null;
    fullName: string;
    nationalityName: string;
    identityNo: string;
    organization: string | null;
    researchTopic: string | null;
    address: string | null;
    phoneNumber: string | null;
    note: string | null;
}

export interface IRequestLedger {
    id: number;
    code: string;
    receivedDate: string;
    readerName: string | null;
    deliveryMethod: number;
    fondsText: string;
    fileCodes: string;
    dossierCount: number;
    totalPages: number;
    authTypeText: string;
    copyFormatText: string;
    note: string | null;
}

export interface IAuthLedger {
    id: number;
    authNo: string;
    signedDate: string;
    documentId: number | null;
    dossierId: number | null;
    documentName: string;
    requestCode: string;
    signerName: string | null;
    note: string | null;
}

export type ILedgerRow = (IReaderLedger | IRequestLedger | IAuthLedger) & { addressPhone?: string };

export interface IFindPagingLedger {
    pageNumber: number;
    pageSize: number;
    fromDate?: string;
    toDate?: string;
}

export interface IExportLedger {
    kind: number;
    fromDate?: string;
    toDate?: string;
    placeName: string;
}
