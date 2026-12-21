import { IBaseRequestPaging } from '@app/ui';

export interface IReader {
    id: number;
    fullName: string;
    identityNo: string;
    email: string;
    nationalityName: string;
    nationality: number;
    nationalityScopeName: string;
    organizationScope: number;
    organizationScopeName: string;
    organization: string | null;
    status: number;
    statusName: string;
    createdDate: string | null;
    deadline: string;
    isOverdue: boolean;
}

export interface IReaderHistory {
    fromStatus: number | null;
    fromStatusName: string | null;
    toStatus: number;
    toStatusName: string;
    note: string | null;
    createdByName: string | null;
    createdDate: string;
}

export interface IReaderDetail extends IReader {
    userId: string | null;
    userName: string | null;
    birthDate: string | null;
    isVietnamese: boolean;
    phoneNumber: string | null;
    address: string | null;
    priorityNote: string | null;
    researchTopic: string | null;
    note: string | null;
    attachmentFileName: string | null;
    reviewedByName: string | null;
    reviewedDate: string | null;
    rejectReason: string | null;
    histories: IReaderHistory[];
}

export interface IFindPagingReader extends IBaseRequestPaging {
    status?: number;
}

export interface ISaveReaderInfo {
    fullName: string;
    birthDate: string | null;
    isVietnamese: boolean;
    nationalityName: string | null;
    identityNo: string;
    email: string;
    phoneNumber: string | null;
    address: string | null;
    organization: string | null;
    priorityNote: string | null;
    researchTopic: string | null;
    note: string | null;
}

export interface IUpdateReader extends ISaveReaderInfo {
    organizationScope: number;
}
