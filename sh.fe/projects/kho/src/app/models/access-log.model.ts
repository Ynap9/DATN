import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingAccessLog extends IBaseRequestPaging {
    fromDate?: string;
    toDate?: string;
    userId?: string;
    action?: number;
    fileCode?: string;
}

export interface IViewAccessLog {
    id: number;
    createdDate: string;
    userId?: string;
    userName?: string;
    account?: string;
    action: number;
    actionName: string;
    dossierId: number;
    documentId?: number;
    fileCode: string;
    docId?: string;
    docIdSuffix?: string;
    ipAddress?: string;
}

export interface IAccessLogUser {
    userId: string;
    userName: string;
}
