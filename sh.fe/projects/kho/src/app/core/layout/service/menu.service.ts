import { computed, inject, Injectable } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter, map } from 'rxjs';
import { SharedService } from '@/services/shared.service';
import { APP_MENU, AppMenuEntry, AppMenuGroup, AppMenuLink } from '../model/layout.models';

export interface VisibleMenuEntry extends AppMenuEntry {
    link: string;
    visibleTabs: AppMenuLink[];
}

export interface VisibleMenuGroup {
    label: string | null;
    items: VisibleMenuEntry[];
}

// Người chỉ thấy ít mục (độc giả, cơ quan nộp) thì menu phẳng, không chia phân hệ
const FLAT_MENU_MAX_ITEMS = 5;

// Cấp theo khung app (providers của AppLayout): đăng nhập lại là dựng lại theo quyền mới
@Injectable()
export class MenuService {
    private readonly _sharedService = inject(SharedService);
    private readonly _router = inject(Router);

    readonly url = toSignal(
        this._router.events.pipe(
            filter((event) => event instanceof NavigationEnd),
            map(() => this._router.url),
        ),
        { initialValue: this._router.url },
    );

    readonly groups: VisibleMenuGroup[] = inject(APP_MENU)
        .map((group: AppMenuGroup) => ({
            label: group.label,
            items: group.items.map((entry) => this.toVisibleEntry(entry)).filter((entry): entry is VisibleMenuEntry => !!entry),
        }))
        .filter((group) => group.items.length);

    readonly isFlat = this.groups.reduce((total, group) => total + group.items.length, 0) <= FLAT_MENU_MAX_ITEMS;

    readonly activeEntry = computed(() => {
        const path = this.path();
        for (const group of this.groups) {
            const entry = group.items.find((item) => this.entryMatches(item, path));
            if (entry) return { group, entry };
        }
        return null;
    });

    // Thanh tab chỉ hiện ở đúng màn danh sách của tab (không hiện ở màn chi tiết) và khi mục có từ 2 tab được quyền
    readonly hubTabs = computed(() => {
        const entry = this.activeEntry()?.entry;
        if (!entry || entry.visibleTabs.length < 2) return null;
        const active = entry.visibleTabs.find((tab) => tab.routerLink === this.path());
        return active ? { tabs: entry.visibleTabs, active } : null;
    });

    isActive(entry: VisibleMenuEntry) {
        return this.activeEntry()?.entry === entry;
    }

    private path() {
        return this.url().split(/[?#]/)[0];
    }

    private toVisibleEntry(entry: AppMenuEntry): VisibleMenuEntry | null {
        if (entry.tabs) {
            const visibleTabs = entry.tabs.filter((tab) => this.canView(tab.permission));
            return visibleTabs.length ? { ...entry, link: visibleTabs[0].routerLink, visibleTabs } : null;
        }
        if (!entry.routerLink || !this.canView(entry.permission)) return null;
        return { ...entry, link: entry.routerLink, visibleTabs: [] };
    }

    private entryMatches(entry: VisibleMenuEntry, path: string) {
        if (entry.visibleTabs.length) return entry.visibleTabs.some((tab) => this.linkMatches(tab, path));
        return this.linkMatches({ label: entry.label, routerLink: entry.link, exact: entry.exact }, path);
    }

    private linkMatches(link: AppMenuLink, path: string) {
        if (link.exact) return path === link.routerLink;
        return [link.routerLink, ...(link.match ?? [])].some((prefix) => path === prefix || path.startsWith(prefix + '/'));
    }

    // permission là một key hoặc mảng key: có một trong số đó là hiện
    private canView(permission?: string | string[]) {
        if (!permission) return true;
        return (Array.isArray(permission) ? permission : [permission]).some((key) => this._sharedService.isGranted(key));
    }
}
