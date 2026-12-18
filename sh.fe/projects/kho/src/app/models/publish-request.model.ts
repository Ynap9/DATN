import { IBaseRequestPaging } from '@app/ui';

export interface IPublishRequest {
    id: number;
    code: string;
    reason: string;
    status: number;
    statusName: string;
    proposedByName: string | null;
    proposedDate: string;
    dossierCount: number;
    isMine: boolean;
}

export interface IPublishRequestDossier {
    dossierId: number;
    fileCode: string;
    title: string;
    oldLevel: number;
    oldLevelName: string;
    newLevel: number;
    newLevelName: string;
    oldNationalityScope: number | null;
    newNationalityScope: number | null;
    newNationalityScopeName: string;
    oldOrganizationScope: number | null;
    newOrganizationScope: number | null;
    newOrganizationScopeName: string;
    applied: boolean;
    skipReason: string | null;
}

export interface IPublishRequestDetail extends IPublishRequest {
    decidedByName: string | null;
    decidedDate: string | null;
    decisionNote: string | null;
    dossiers: IPublishRequestDossier[];
}

export interface IFindPagingPublishRequest extends IBaseRequestPaging {
    status?: number;
}

export interface ICreatePublishRequest {
    dossierIds: number[];
    level: number;
    nationalityScope: number | null;
    organizationScope: number | null;
    reason: string;
}

export interface ICreatePublishRequestResult {
    id: number;
    code: string;
    autoApproved: boolean;
    appliedCount: number;
    skippedCount: number;
}

export interface IApprovePublishRequestResult {
    appliedCount: number;
    skippedCount: number;
}
