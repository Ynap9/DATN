import { IBaseRequestPaging } from '@app/ui';

export interface IFindPagingMyNotification extends IBaseRequestPaging {
    isRead?: boolean;
    // Lọc nhiều Type một lần (nhóm); BE nhận ?types=A&types=B
    types?: string[];
    fromDate?: string;
    toDate?: string;
}

export interface INotification {
    id: number;
    type: string;
    title: string;
    body: string;
    // Chỉ có ở dòng của quản trị
    backgroundTaskId: number | null;
    // Đối tượng nghiệp vụ của tin (vd Dossier + id hồ sơ) để mở đúng màn
    refType: string | null;
    refId: string | null;
    groupCount: number;
    isRead: boolean;
    readDate: string | null;
    createdDate: string;
}

// Sự kiện SignalR NotificationCreated: kèm số chưa đọc sau khi thêm
export interface INotificationCreatedEvent {
    id: number;
    type: string;
    title: string;
    body: string;
    backgroundTaskId: number | null;
    refType: string | null;
    refId: string | null;
    createdDate: string;
    unreadCount: number;
}

// Sự kiện SignalR NotificationRead: số chưa đọc còn lại sau khi đọc ở bất kỳ tab nào
export interface INotificationReadEvent {
    unreadCount: number;
}
