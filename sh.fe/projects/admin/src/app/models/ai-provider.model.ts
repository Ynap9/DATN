import { IBaseRequestPaging } from '@/shared/models/request-paging.base.models';

export interface IFindPagingAiProvider extends IBaseRequestPaging {
    protocol?: string;
    scope?: string;
    isActive?: boolean | null;
}

export interface IViewAiProvider {
    id: number;
    code: string;
    name: string;
    protocol: string;
    baseUrl: string;
    scope: string;
    hasApiKey: boolean;
    apiKeyFingerprint: string | null;
    isActive: boolean;
    modelCount: number;
    createdDate: string | null;
}

export interface IAiProviderDetail extends IViewAiProvider {
    apiKeyHeaderName: string | null;
    apiKeyHeaderPrefix: string | null;
    timeoutSeconds: number;
    maxConcurrency: number;
    rateLimitPerMinute: number | null;
    extraHeaders: Record<string, string>;
    createdBy: string | null;
    modifiedBy: string | null;
    modifiedDate: string | null;
}

export interface IUpdateAiProvider {
    name: string;
    protocol: string;
    baseUrl: string;
    scope: string;
    apiKeyHeaderName: string | null;
    apiKeyHeaderPrefix: string | null;
    timeoutSeconds: number;
    maxConcurrency: number;
    rateLimitPerMinute: number | null;
    extraHeaders: Record<string, string> | null;
    isActive: boolean;
}

export interface ICreateAiProvider extends IUpdateAiProvider {
    code: string;
}

export interface IAiProviderApiKeyResult {
    hasApiKey: boolean;
    apiKeyFingerprint: string | null;
}
