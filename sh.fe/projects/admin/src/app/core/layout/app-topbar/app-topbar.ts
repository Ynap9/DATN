import { Component, computed, inject, OnInit } from '@angular/core';
import { MenuItem } from 'primeng/api';
import { LayoutService } from '../service/layout.service';
import { CommonModule } from '@angular/common';
import { ShBreadcrumbComponent } from '@sh/ui';
import { SharedService } from '@/services/shared.service';
import { RealtimeService } from '@/core/realtime/realtime.service';
import { REALTIME_STATUS } from '@/shared/constants/realtime.constants';
import { AppNotificationBell } from '../app-notification-bell/app-notification-bell';

@Component({
    selector: 'app-topbar',
    imports: [CommonModule, ShBreadcrumbComponent, AppNotificationBell],
    templateUrl: './app-topbar.html',
    styleUrl: './app-topbar.scss',
})
export class AppTopbar implements OnInit {

    items!: MenuItem[];

    layoutService = inject(LayoutService);
    private readonly _sharedService = inject(SharedService);
    private readonly _realtimeService = inject(RealtimeService);

    // Đang nối lại hoặc mất kết nối đều hiện cam "Đang kết nối lại"
    readonly isOnline = computed(() => this._realtimeService.status() === REALTIME_STATUS.CONNECTED);

    today = '';

    get displayName(): string {
        const user = this._sharedService.currentUser;
        return user?.fullName || user?.userName || '';
    }

    ngOnInit(): void {
        this.today = new Date().toLocaleDateString('vi-VN', {
            weekday: 'long',
            day: 'numeric',
            month: 'long',
            year: 'numeric',
        });
    }
}
