import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingPublicDossier extends IBaseRequestPaging {
    fondsId?: number;
    fromYear?: number;
    toYear?: number;
    kind?: number;
    topicId?: number;
}

export interface IViewPublicDossier {
    id: number;
    fileCode: string;
    title: string;
    fondsName: string;
    fromYear?: number;
    toYear?: number;
    kind: number;
    kindName: string;
    publishLevel: number;
    publishLevelName: string;
}

export interface IPublicDossierDetail {
    id: number;
    fileCode: string;
    title: string;
    fondsName: string;
    startDate?: string;
    endDate?: string;
    kind: number;
    kindName: string;
    totalDoc: number;
    numberOfPage: number;
    languageName?: string;
    keyword?: string;
    modeName?: string;
    publishLevel: number;
    publishLevelName: string;
}

export interface IPublicDocument {
    id: number;
    docId: string;
    orderNo: number;
    codeNumber?: string;
    codeNotation?: string;
    issuedDate?: string;
    subject?: string;
    numberOfPage?: string;
}

export interface IPublicTopic {
    id: number;
    name: string;
    description?: string;
    fromYear?: number;
    toYear?: number;
    dossierCount: number;
}

export interface IPublicDocumentType {
    id: number;
    code: string;
    name: string;
}

export interface IPublicFonds {
    id: number;
    code: string;
    name: string;
}
