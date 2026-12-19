import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingDisposalList extends IBaseRequestPaging {
    year?: number;
    reason?: number;
    status?: number;
}

export interface IDisposalListItem {
    id: number;
    listYear: number;
    level: string;
    dossierId: number;
    documentId: number | null;
    code: string;
    title: string;
    maintenance: string | null;
    maintenanceName: string | null;
    documentCount: number | null;
    numberOfPage: number | null;
    reason: number;
    reasonName: string;
    reasonText: string;
    note: string | null;
    status: number;
    statusName: string;
    handleNote: string | null;
    handledDate: string | null;
}

export interface IDisposalCodeOption {
    code: string;
    name: string;
}

export interface IDisposalMissingField {
    element: string;
    label: string;
    dataType: number;
    options: IDisposalCodeOption[];
}

export interface IDisposalExtendForm {
    id: number;
    level: string;
    code: string;
    title: string;
    maintenance: string | null;
    maintenanceName: string | null;
    expiryYear: number | null;
    maintenanceOptions: IDisposalCodeOption[];
    missingFields: IDisposalMissingField[];
}

export interface IExtendDisposalItem {
    maintenance: string;
    reason: string;
    values: Record<string, string>;
}

export interface IExportDisposalList {
    year: number;
    symbolNo: string;
    placeName: string;
}

export interface IDisposalScanResult {
    listYear: number;
    expiredDossierCount: number;
    expiredDocumentCount: number;
    duplicateDossierCount: number;
}
