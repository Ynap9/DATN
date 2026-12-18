export interface IFindPagingFonds {
    pageNumber: number;
    pageSize: number;
    keyword?: string;
    type?: number;
    agencyId?: number;
    status?: number;
}

export interface IViewFondsListItem {
    id: number;
    code: string;
    name: string;
    type: number;
    agencyId: number | null;
    agencyName: string | null;
    fromYear: number | null;
    toYear: number | null;
    dossierCount: number;
    status: number;
}

export interface IViewFondsDetail {
    id: number;
    code: string;
    name: string;
    type: number;
    agencyId: number | null;
    agencyName: string | null;
    classificationType: number;
    status: number;
    closedDate: string | null;
    closeBasis: string | null;
    closeReason: string | null;
    closedBy: string | null;
    closedByName: string | null;
    // Mã ngôn ngữ cách nhau dấu phẩy
    language: string | null;
    languageNames: string[];
    riskRecovery: boolean;
    note: string | null;
    fromYear: number | null;
    toYear: number | null;
    dossierCount: number;
    totalDocumentCount: number;
    accessionCount: number;
    groupCount: number;
    hasAccession: boolean;
}

export interface ISaveFonds {
    code: string;
    name: string;
    type: number;
    agencyId: number | null;
    // Chỉ gửi khi thêm; đổi kiểu ở tab Phương án phân loại
    classificationType?: number;
    language: string | null;
    riskRecovery: boolean;
    note: string | null;
}

export interface ICloseFonds {
    closedDate: string;
    basis: string | null;
    reason: string;
}

export interface IViewFondsLanguage {
    code: string;
    name: string;
}

export interface IViewFondsGroup {
    id: number;
    parentId: number | null;
    level: number;
    number: string | null;
    name: string;
    isSystem: boolean;
    dossierCount: number;
    hasChildren: boolean;
}

export interface IViewFondsAccession {
    id: number;
    accessionNo: number | null;
    createdDate: string | null;
    agencyId: number;
    agencyName: string;
    dossierCount: number;
    documentCount: number;
    status: number;
    statusName: string;
    createdByName: string | null;
}
