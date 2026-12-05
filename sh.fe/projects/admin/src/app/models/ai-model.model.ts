import { IBaseRequestPaging } from '@/shared/models/request-paging.base.models';

export interface IFindPagingAiModel extends IBaseRequestPaging {
    providerId?: number;
    isActive?: boolean | null;
    capability?: string;
}

export interface IViewAiModel {
    id: number;
    providerId: number;
    providerName: string | null;
    providerProtocol: string | null;
    code: string;
    displayName: string;
    remoteModelName: string;
    capabilities: string[];
    maxOutputTokens: number;
    isActive: boolean;
    createdDate: string | null;
}

export interface IAiModelDetail extends IViewAiModel {
    defaultParamsJson: string;
    requestTemplateJson: string | null;
    responseMappingJson: string | null;
    createdBy: string | null;
    modifiedBy: string | null;
    modifiedDate: string | null;
}

export interface IUpdateAiModel {
    displayName: string;
    remoteModelName: string;
    capabilities: string[];
    maxOutputTokens: number;
    defaultParamsJson: string | null;
    requestTemplateJson: string | null;
    responseMappingJson: string | null;
    isActive: boolean;
}

export interface ICreateAiModel extends IUpdateAiModel {
    providerId: number;
    code: string;
}
