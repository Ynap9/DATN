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
    // Chỉ dòng Xem xét hủy; có cảnh báo thì phải tích "Đã xem cảnh báo" khi đưa vào đề nghị hủy
    warnings: IDisposalWarning[];
    // Đề nghị hủy chưa xong đang giữ dòng
    proposalId: number | null;
    proposalCode: string | null;
}

export interface IDisposalWarning {
    type: number;
    text: string;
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
