import { Component, ElementRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { SharedService } from '@/services/shared.service';
import { APP_MENU } from '../model/layout.models';
import { AppMenuitem } from '../app-menuitem/app-menuitem';
import { LayoutService } from '../service/layout.service';

@Component({
    selector: 'app-menu',
    imports: [AppMenuitem],
    templateUrl: './app-menu.html',
    styleUrl: './app-menu.scss',
})
export class AppMenu {
    private readonly _sharedService = inject(SharedService);
    private readonly _layoutService = inject(LayoutService);
    private readonly _host: HTMLElement = inject(ElementRef).nativeElement;

    model = inject(APP_MENU)
        .map((group) => ({
            ...group,
            items: group.items?.filter((item) => this.canView(item['permission'])),
        }))
        .filter((group) => group.items?.length);

    constructor() {
        inject(Router)
            .events.pipe(
                filter((event) => event instanceof NavigationEnd),
                takeUntilDestroyed(),
            )
            // Chờ routerLinkActive gắn class cho màn mới rồi mới tìm mục sáng
            .subscribe(() => setTimeout(() => this.scrollToActiveItem()));
    }

    // Cuộn riêng vùng menu (host có overflow-y) để mục sáng lọt vào tầm nhìn; không dùng scrollIntoView vì nó có thể cuộn cả trang.
    // Sidebar thu gọn thì giữ nguyên
    private scrollToActiveItem() {
        const state = this._layoutService.layoutState();
        if (state.staticMenuDesktopInactive && this._layoutService.isDesktop()) return;
        const link = this._host.querySelector<HTMLElement>('a.active-route');
        if (!link) return;
        const hostRect = this._host.getBoundingClientRect();
        const linkRect = link.getBoundingClientRect();
        if (linkRect.top < hostRect.top) {
            this._host.scrollTop -= hostRect.top - linkRect.top;
        } else if (linkRect.bottom > hostRect.bottom) {
            this._host.scrollTop += linkRect.bottom - hostRect.bottom;
        }
    }

    // permission là một key hoặc mảng key: có một trong số đó là hiện mục menu
    private canView(permission?: string | string[]) {
        if (!permission) return true;
        return (Array.isArray(permission) ? permission : [permission]).some((key) => this._sharedService.isGranted(key));
    }
}
