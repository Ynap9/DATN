import { Component, computed, DestroyRef, effect, inject } from '@angular/core';
import { LayoutService } from '../service/layout.service';
import { CommonModule } from '@angular/common';
import { RouterOutlet } from '@angular/router';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { ToastModule } from 'primeng/toast';
import { AppTopbar } from '../app-topbar/app-topbar';
import { AppSidebar } from '../app-sidebar/app-sidebar';
import { AppHubTabs } from '../app-hub-tabs/app-hub-tabs';
import { MenuService } from '../service/menu.service';
import { NotificationStore } from '@/core/notification/notification.store';
import { RealtimeService } from '@/core/realtime/realtime.service';

@Component({
    selector: 'app-layout',
    imports: [CommonModule, RouterOutlet, ToastModule, ConfirmDialog, AppTopbar, AppSidebar, AppHubTabs],
    providers: [MenuService],
    templateUrl: './app-layout.html',
    styleUrl: './app-layout.scss',
})
export class AppLayout {
    layoutService = inject(LayoutService);
    private readonly _realtimeService = inject(RealtimeService);
    private readonly _notificationStore = inject(NotificationStore);

    constructor() {
        // Khung này chỉ có sau khi đăng nhập: vào thì mở kết nối realtime + nạp thông báo, rời (đăng xuất / hết phiên) thì đóng
        this._realtimeService.start();
        this._notificationStore.start();
        inject(DestroyRef).onDestroy(() => {
            this._notificationStore.stop();
            this._realtimeService.stop();
        });

        effect(() => {
            const state = this.layoutService.layoutState();
            if (state.mobileMenuActive) {
                document.body.classList.add('blocked-scroll');
            } else {
                document.body.classList.remove('blocked-scroll');
            }
        });
    }

    containerClass = computed(() => {
        const config = this.layoutService.layoutConfig();
        const state = this.layoutService.layoutState();
        return {
            'layout-overlay': config.menuMode === 'overlay',
            'layout-static': config.menuMode === 'static',
            'layout-static-inactive': state.staticMenuDesktopInactive && config.menuMode === 'static',
            'layout-overlay-active': state.overlayMenuActive,
            'layout-mobile-active': state.mobileMenuActive
        };
    })
}
