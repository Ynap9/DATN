import { IBaseRequestPaging } from '@/shared/models/request-paging.base.models';

// Cấu hình chấm mẫu của dự án; chưa có thì BE trả mặc định (isDefault = true)
export interface IQaSamplingConfig {
    projectId: number;
    isEnabled: boolean;
    samplePercent: number;
    thresholdPercent: number;
    isDefault: boolean;
    modifiedBy: string | null;
    modifiedDate: string | null;
}

export interface IUpdateQaSamplingConfig {
    projectId: number;
    isEnabled: boolean;
    samplePercent: number;
    thresholdPercent: number;
}

// Người nhập của cặp kèm QA được phân (dự án chấm mẫu)
export interface IQaReviewer {
    dataUserId: string;
    userName: string | null;
    fullName: string | null;
    isActive: boolean;
    heldTicketCount: number;
    qaUserId: string | null;
    qaUserName: string | null;
    qaFullName: string | null;
}

export interface IFindQaReviewer extends IBaseRequestPaging {
    isUnassigned?: boolean;
}

// qaUserId = null: bỏ phân
export interface IUpdateQaReviewer {
    dataUserIds: string[];
    qaUserId: string | null;
}

export interface IUpdateQaReviewerResult {
    assignedCount: number;
    unassignedCount: number;
    unchangedCount: number;
}

export interface IFindQaTicket extends IBaseRequestPaging {
    projectId?: number;
    documentTypeId?: number;
    mode?: string;
    statuses?: string[];
}

// Phiếu QA; với phiếu chấm mẫu: sampleSize = n, failThreshold = k (null khi chưa bốc)
export interface IQaSampleTicket {
    id: number;
    projectId: number;
    documentTypeId: number;
    qaUserId: string;
    qaUserName: string | null;
    mode: string;
    documentCount: number;
    passedCount: number;
    sampleSize: number | null;
    maxFailed: number | null;
    failThreshold: number | null;
    dataTicketId: number | null;
    dataUserId: string | null;
    dataUserName: string | null;
    dataFullName: string | null;
    round: number;
    rejectedCount: number;
    reviewedCount: number;
    failedCount: number;
    status: string;
    createdDate: string | null;
    concludedDate: string | null;
}
