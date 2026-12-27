import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingSearchKeyword extends IBaseRequestPaging {
    fromDate?: string;
    toDate?: string;
    userId?: string;
    audience?: number;
    keyword?: string;
}

export interface IViewSearchKeyword {
    id: number;
    createdDate: string;
    userName?: string;
    account?: string;
    audience: number;
    audienceName: string;
    keyword: string;
    searchTab: number;
    searchTabName: string;
    resultCount: number;
}

export interface ISearchKeywordUser {
    userId: string;
    userName: string;
}
