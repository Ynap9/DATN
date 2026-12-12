import { effect, inject, Injectable, signal, untracked } from '@angular/core';
import { MessageService } from 'primeng/api';
import { forkJoin, Subscription } from 'rxjs';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { INotification, INotificationCreatedEvent, INotificationReadEvent } from '@/models/notification.model';
import { NotificationService } from '@/services/notification.service';
import { NOTIFICATION_LATEST_SIZE, NOTIFICATION_TOAST_TYPES } from '@/shared/constants/notification.constants';
import { REALTIME_EVENT, REALTIME_STATUS } from '@/shared/constants/realtime.constants';

// Số chưa đọc + 20 tin mới nhất cho chuông. Nguồn chính là REST; sự kiện SignalR chỉ cập nhật thêm,
// nên mỗi lần nối lại đều nạp lại REST (tin phát lúc mất mạng không tới được).
@Injectable({ providedIn: 'root' })
export class NotificationStore {
    private readonly _notificationService = inject(NotificationService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _messageService = inject(MessageService);

    private readonly _unreadCount = signal(0);
    private readonly _latest = signal<INotification[]>([]);
    readonly unreadCount = this._unreadCount.asReadonly();
    readonly latest = this._latest.asReadonly();

    private _subscription: Subscription | null = null;
    private _loadSubscription: Subscription | undefined;
    private _hasConnected = false;

    constructor() {
        // Lần kết nối đầu đã có lần nạp của start(); các lần kết nối sau là nối lại sau mất mạng
        effect(() => {
            if (this._realtimeService.status() !== REALTIME_STATUS.CONNECTED || !this._subscription) return;
            untracked(() => {
                if (this._hasConnected) this.reload();
                this._hasConnected = true;
            });
        });
    }

    // Vào khung đã đăng nhập: nạp REST và nghe 2 sự kiện
    start() {
        if (this._subscription) return;
        this._subscription = new Subscription();
        this._subscription.add(
            this._realtimeService
                .on<INotificationCreatedEvent>(REALTIME_EVENT.NOTIFICATION_CREATED)
                .subscribe((event) => this.onCreated(event)),
        );
        this._subscription.add(
            this._realtimeService
                .on<INotificationReadEvent>(REALTIME_EVENT.NOTIFICATION_READ)
                .subscribe((event) => this.setUnreadCount(event.unreadCount)),
        );
        this.reload();
    }

    // Rời khung (đăng xuất / hết phiên): bỏ nghe và xoá dữ liệu của người cũ
    stop() {
        this._subscription?.unsubscribe();
        this._subscription = null;
        this._loadSubscription?.unsubscribe();
        this._hasConnected = false;
        this._unreadCount.set(0);
        this._latest.set([]);
    }

    // Nạp lại số chưa đọc + 20 tin mới nhất; lần gọi sau huỷ lần trước
    reload() {
        this._loadSubscription?.unsubscribe();
        this._loadSubscription = forkJoin([
            this._notificationService.findMyPaging({ pageNumber: 1, pageSize: NOTIFICATION_LATEST_SIZE }),
            this._notificationService.countMyUnread(),
        ]).subscribe(([paging, unread]) => {
            if (paging.status === 1) this._latest.set(paging.data.items);
            if (unread.status === 1) this._unreadCount.set(unread.data);
        });
    }

    // Đánh dấu một tin đã đọc; số chưa đọc lấy theo BE trả về
    markRead(id: number) {
        this._notificationService.markRead(id).subscribe((res) => {
            if (res.status !== 1) return;
            this._unreadCount.set(res.data);
            this._latest.update((items) => items.map((item) => (item.id === id ? { ...item, isRead: true } : item)));
        });
    }

    // Đọc hết, số lấy theo BE trả; readIds (tin chưa đọc lúc mở chuông) đánh dấu theo id vì số có thể > 0 khi tin mới tới sau câu UPDATE
    markAllRead(readIds?: ReadonlySet<number>) {
        this._notificationService.markAllRead().subscribe((res) => {
            if (res.status !== 1) return;
            if (readIds) {
                this._latest.update((items) => items.map((item) => (!item.isRead && readIds.has(item.id) ? { ...item, isRead: true } : item)));
            }
            this.setUnreadCount(res.data);
        });
    }

    // Tin mới hoặc tin gom (cùng id) lên đầu; giữ tên dự án / loại văn bản của dòng cũ vì sự kiện không mang
    private onCreated(event: INotificationCreatedEvent) {
        const { unreadCount, ...fields } = event;
        this._latest.update((items) => {
            const previous = items.find((item) => item.id === event.id);
            const notification: INotification = {
                projectName: null,
                documentTypeName: null,
                groupCount: 1,
                ...previous,
                ...fields,
                isRead: false,
                readDate: null,
            };
            return [notification, ...items.filter((item) => item.id !== event.id)].slice(0, NOTIFICATION_LATEST_SIZE);
        });
        this._unreadCount.set(unreadCount);
        if (NOTIFICATION_TOAST_TYPES.includes(event.type)) {
            this._messageService.add({ severity: 'info', summary: event.title, detail: event.body });
        }
    }

    // Số về 0 (đọc hết ở tab này hoặc tab khác) thì đánh dấu đã đọc cả danh sách đang giữ
    private setUnreadCount(unreadCount: number) {
        this._unreadCount.set(unreadCount);
        if (unreadCount === 0) {
            this._latest.update((items) => items.map((item) => (item.isRead ? item : { ...item, isRead: true })));
        }
    }
}
