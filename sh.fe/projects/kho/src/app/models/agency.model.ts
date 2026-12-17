import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingAgency extends IBaseRequestPaging {
    status?: number;
}

export interface IViewAgency {
    id: number;
    code: string;
    name: string;
    shortName: string;
    parentName: string | null;
    status: number;
    accountCount: number;
    fondsCodes: string[] | null;
}

export interface IViewAgencyDetail {
    id: number;
    code: string;
    name: string;
    shortName: string;
    parentName: string | null;
    address: string | null;
    contactName: string | null;
    phone: string | null;
    email: string | null;
    note: string | null;
    status: number;
    accountCount: number;
    hasAccession: boolean;
}

export interface IAgencySelect {
    id: number;
    code: string;
    name: string;
    status: number;
}

export interface ICreateAgency {
    code: string;
    name: string;
    shortName: string;
    parentName: string | null;
    address: string | null;
    contactName: string | null;
    phone: string | null;
    email: string | null;
    note: string | null;
}

export interface IUpdateAgency extends ICreateAgency {
    id: number;
}

export interface IViewAgencyAccount {
    userId: string;
    userName: string;
    fullName: string;
    email: string;
    phoneNumber: string | null;
    isLocked: boolean;
}

export interface ICreateAgencyAccount {
    userName: string;
    fullName: string;
    email: string;
    phoneNumber?: string;
    isRandomPassword: boolean;
    password?: string;
    passwordConfirm?: string;
}
