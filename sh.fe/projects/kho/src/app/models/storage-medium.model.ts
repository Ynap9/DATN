import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingStorageMedium extends IBaseRequestPaging {
    type?: number;
    status?: number;
    deadline?: number;
}

export interface IStorageMedium {
    id: number;
    code: string;
    name: string;
    type: number;
    typeName: string;
    purpose: number;
    purposeName: string;
    capacityGb?: number | null;
    inUseDate: string;
    durabilityYears?: number | null;
    durabilityEndDate?: string | null;
    convertDeadline: string;
    deadlineState: number;
    status: number;
    statusName: string;
    replacedById?: number | null;
    replacedByCode?: string | null;
    convertedDate?: string | null;
}

export interface IStorageMediumDetail extends IStorageMedium {
    serialNumber?: string | null;
    location?: string | null;
    note?: string | null;
    isReplacement: boolean;
}

export interface ISaveStorageMedium {
    code: string;
    name: string;
    type: number;
    serialNumber: string | null;
    capacityGb: number | null;
    purpose: number;
    location: string | null;
    inUseDate: string;
    durabilityYears: number | null;
    durabilityEndDate: string | null;
    note: string | null;
}

export interface IChangeStorageMediumStatus {
    status: number;
    replacedById?: number | null;
    convertedDate?: string | null;
}

export interface IStorageMediumOption {
    id: number;
    code: string;
    name: string;
}
