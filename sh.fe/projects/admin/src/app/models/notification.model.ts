import { IBaseRequestPaging } from '@/shared/models/request-paging.base.models';

export interface IFindPagingMyNotification extends IBaseRequestPaging {
    isRead?: boolean;
    // Lọc nhiều Type một lần (nhóm); BE nhận ?types=A&types=B
    types?: string[];
    projectId?: number;
    fromDate?: string;
    toDate?: string;
}

export interface INotification {
    id: number;
    type: string;
    title: string;
    body: string;
    projectId: number | null;
    projectName: string | null;
    documentTypeId: number | null;
    documentTypeName: string | null;
    // Chỉ có ở dòng của Admin khi tác vụ nền lỗi
    backgroundTaskId: number | null;
    // Chỉ tin chấm mẫu chốt phiếu: true đạt, false trượt
    isPassed: boolean | null;
    groupCount: number;
    isRead: boolean;
    readDate: string | null;
    createdDate: string;
}

// Sự kiện SignalR NotificationCreated: không có tên dự án / loại văn bản, kèm số chưa đọc sau khi thêm
export interface INotificationCreatedEvent {
    id: number;
    type: string;
    title: string;
    body: string;
    projectId: number | null;
    documentTypeId: number | null;
    backgroundTaskId: number | null;
    isPassed: boolean | null;
    createdDate: string;
    unreadCount: number;
}

// Sự kiện SignalR NotificationRead: số chưa đọc còn lại sau khi đọc ở bất kỳ tab nào
export interface INotificationReadEvent {
    unreadCount: number;
}

export interface IReturnedSubmission {
    submissionId: number;
    fileName: string;
    box: string;
    profileRange: string;
    reason: string | null;
    fieldNames: string[];
    returnedDate: string | null;
}
