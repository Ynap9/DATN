import { IBaseRequestPaging } from '@/shared/models/request-paging.base.models';

// Lọc danh sách tác vụ; fromDate / toDate dạng yyyy-MM-dd theo ngày tạo
export interface IFindPagingBackgroundTask extends IBaseRequestPaging {
    kind?: string;
    status?: number;
    projectId?: number;
    documentTypeId?: number;
    fromDate?: string;
    toDate?: string;
}

export interface IBackgroundTask {
    id: number;
    kind: string;
    // Tên cho người đọc do BE dựng ("Import Google · Ghi đè", "Xuất Excel"…); Kind lạ thì bằng kind
    title: string;
    status: number;
    projectId: number | null;
    projectName: string | null;
    documentTypeId: number | null;
    documentTypeName: string | null;
    createdByUserId: string;
    createdByFullName: string | null;
    attempt: number;
    maxAttempts: number;
    progress: number;
    progressText: string | null;
    errorMessage: string | null;
    createdDate: string;
    startedDate: string | null;
    finishedDate: string | null;
}

export interface IBackgroundTaskDetail extends IBackgroundTask {
    // Chỉ Admin nhận, người khác null
    errorDetail: string | null;
    hangfireJobId: string | null;
}

// Sự kiện SignalR BackgroundTaskUpdated (không có title, tên dự án, người tạo)
export interface IBackgroundTaskUpdatedEvent {
    id: number;
    kind: string;
    status: number;
    progress: number;
    progressText: string | null;
    projectId: number | null;
    documentTypeId: number | null;
}
