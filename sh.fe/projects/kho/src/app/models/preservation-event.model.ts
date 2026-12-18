import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingPreservationEvent extends IBaseRequestPaging {
    dossierId: number;
    eventType?: string;
    scope: number;
}

export interface IPreservationEvent {
    id: number;
    eventDate: string;
    // Mã PREMIS (tiếng Anh)
    eventType: string;
    label: string;
    objectType: number;
    objectId: number;
    objectLabel: string;
    agentName: string;
    detail: string | null;
    outcome: number;
}
