export interface ITopic {
    id: number;
    name: string;
    dossierCount: number;
    publishedDossierCount: number;
    isPublic: boolean;
    nationalityScope: number | null;
    organizationScope: number | null;
}

export interface ITopicDetail {
    id: number;
    name: string;
    description: string | null;
    dossierCount: number;
    publishedDossierCount: number;
    isPublic: boolean;
    nationalityScope: number | null;
    organizationScope: number | null;
}

export interface ISaveTopic {
    name: string;
    description: string | null;
}

export interface ITopicDossier {
    id: number;
    fileCode: string;
    title: string;
    fondsId: number;
    fondsCode: string;
    fromYear: number | null;
    toYear: number | null;
    status: number;
    statusName: string;
    publishLevel: number;
    publishLevelName: string;
}

export interface IUpdateTopicPublic {
    isPublic: boolean;
    nationalityScope: number | null;
    organizationScope: number | null;
}
