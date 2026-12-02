import { formatDate } from '@angular/common';
import { Component, computed, DestroyRef, inject, LOCALE_ID, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { Popover, PopoverModule } from 'primeng/popover';
import { Subscription } from 'rxjs';
import { NotificationStore } from '@/core/notification/notification.store';
import { NotificationActionService } from '@/core/notification/notification-action.service';
import { INotification } from '@/models/notification.model';
import { NotificationService } from '@/services/notification.service';
import {
    NOTIFICATION_BADGE_MAX,
    NOTIFICATION_DEFAULT_ICON,
    NOTIFICATION_ICONS,
    NOTIFICATION_LATEST_SIZE,
    NOTIFICATION_PAGE_URL,
} from '@/shared/constants/notification.constants';

type PopoverTab = 'all' | 'unread';

interface INotificationGroup {
    label: string;
    items: INotification[];
}

const MINUTE_MS = 60_000;

// Nút chuông trên topbar + popover 20 tin mới nhất (tab Chưa đọc gọi REST riêng vì store chỉ giữ 20 tin mới nhất)
@Component({
    selector: 'app-notification-bell',
    imports: [PopoverModule],
    templateUrl: './app-notification-bell.html',
})
export class AppNotificationBell {
    private readonly _notificationStore = inject(NotificationStore);
    private readonly _notificationService = inject(NotificationService);
    private readonly _notificationActionService = inject(NotificationActionService);
    private readonly _router = inject(Router);
    private readonly _destroyRef = inject(DestroyRef);
    private readonly _locale = inject(LOCALE_ID);
    private readonly _popover = viewChild.required<Popover>('popover');

    readonly unreadCount = this._notificationStore.unreadCount;
    readonly badgeText = computed(() =>
        this.unreadCount() > NOTIFICATION_BADGE_MAX ? `${NOTIFICATION_BADGE_MAX}+` : String(this.unreadCount()),
    );
    readonly isOpen = signal(false);
    readonly activeTab = signal<PopoverTab>('all');
    readonly loadingUnread = signal(false);
    private readonly _unreadItems = signal<INotification[]>([]);
    private _unreadSubscription: Subscription | undefined;

    readonly groups = computed(() => this.groupByDay(this.activeTab() === 'all' ? this._notificationStore.latest() : this._unreadItems()));

    toggle(event: Event) {
        this._popover().toggle(event);
    }

    onShow() {
        this.isOpen.set(true);
        if (this.activeTab() === 'unread') this.loadUnread();
    }

    selectTab(tab: PopoverTab) {
        this.activeTab.set(tab);
        if (tab === 'unread') this.loadUnread();
    }

    // Bấm dòng: đánh dấu đã đọc rồi đi theo loại tin
    open(notification: INotification) {
        this.markRead(notification);
        this._notificationActionService.open(notification);
    }

    // Bấm link hành động trong dòng: không để lan lên bấm dòng
    runLink(notification: INotification, event: Event) {
        event.stopPropagation();
        this.markRead(notification);
        this._notificationActionService.runLink(notification);
    }

    linkLabelOf(notification: INotification) {
        return this._notificationActionService.linkLabel(notification);
    }

    markAllRead() {
        this._notificationStore.markAllRead();
        this._unreadItems.update((items) => items.map((item) => ({ ...item, isRead: true })));
    }

    viewAll() {
        this._popover().hide();
        this._router.navigateByUrl(NOTIFICATION_PAGE_URL);
    }

    iconOf(notification: INotification) {
        return NOTIFICATION_ICONS[notification.type] ?? NOTIFICATION_DEFAULT_ICON;
    }

    // Dưới 60 phút "n phút"; hôm nay / hôm qua "HH:mm"; cũ hơn "dd/MM HH:mm"
    timeOf(notification: INotification) {
        const created = new Date(notification.createdDate);
        const minutes = Math.floor((Date.now() - created.getTime()) / MINUTE_MS);
        if (minutes < 60) return `${Math.max(minutes, 1)} phút`;
        return formatDate(created, this.daysAgo(created) <= 1 ? 'HH:mm' : 'dd/MM HH:mm', this._locale);
    }

    // Đánh dấu đã đọc (dòng đã đọc thì không gọi API) và đóng popover
    private markRead(notification: INotification) {
        if (!notification.isRead) {
            this._notificationStore.markRead(notification.id);
            this._unreadItems.update((items) => items.map((item) => (item.id === notification.id ? { ...item, isRead: true } : item)));
        }
        this._popover().hide();
    }

    private loadUnread() {
        this._unreadSubscription?.unsubscribe();
        this.loadingUnread.set(true);
        this._unreadSubscription = this._notificationService
            .findMyPaging({ pageNumber: 1, pageSize: NOTIFICATION_LATEST_SIZE, isRead: false })
            .pipe(takeUntilDestroyed(this._destroyRef))
            .subscribe((res) => {
                this.loadingUnread.set(false);
                if (res.status === 1) this._unreadItems.set(res.data.items);
            });
    }

    // Danh sách đã sắp mới nhất trước nên nhóm giữ thứ tự Hôm nay → Hôm qua → Trước đó
    private groupByDay(items: INotification[]): INotificationGroup[] {
        const groups: INotificationGroup[] = [];
        items.forEach((item) => {
            const days = this.daysAgo(new Date(item.createdDate));
            const label = days === 0 ? 'Hôm nay' : days === 1 ? 'Hôm qua' : 'Trước đó';
            const last = groups.at(-1);
            if (last?.label === label) {
                last.items.push(item);
            } else {
                groups.push({ label, items: [item] });
            }
        });
        return groups;
    }

    // Số ngày lịch tính từ hôm nay (0 = hôm nay)
    private daysAgo(date: Date) {
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        const day = new Date(date);
        day.setHours(0, 0, 0, 0);
        return Math.round((today.getTime() - day.getTime()) / (24 * 60 * MINUTE_MS));
    }
}
