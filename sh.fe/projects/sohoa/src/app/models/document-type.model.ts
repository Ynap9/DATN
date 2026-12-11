import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingDocumentType extends IBaseRequestPaging {}

export interface IViewDocumentType {
    id: number;
    name: string;
    defaultView: number;
    fieldCount: number;
    projectCount: number;
    createdDate: string | null;
}

export interface IDocumentTypeDropdown {
    id: number;
    name: string;
}

export interface ICreateDocumentType {
    name: string;
    defaultView: number;
}

export interface IUpdateDocumentType {
    name: string;
    defaultView: number;
}
