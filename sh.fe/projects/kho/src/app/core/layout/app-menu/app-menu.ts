import { Component, computed, effect, ElementRef, HostListener, inject, signal, untracked, viewChild } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { RouterLink } from '@angular/router';
import { LayoutService } from '../service/layout.service';
import { MenuService, VisibleMenuEntry } from '../service/menu.service';

@Component({
    selector: 'app-menu',
    imports: [RouterLink, NgTemplateOutlet],
    templateUrl: './app-menu.html',
    styleUrl: './app-menu.scss',
})
export class AppMenu {
    private readonly _layoutService = inject(LayoutService);
    private readonly _host: HTMLElement = inject(ElementRef).nativeElement;
    private readonly _searchInput = viewChild<ElementRef<HTMLInputElement>>('searchInput');

    readonly menu = inject(MenuService);
    // Mặc định mở hết; phân hệ người dùng đóng được nhớ lại ở trình duyệt
    readonly closedGroups = signal<Set<string>>(readClosedGroups());
    readonly query = signal('');

    readonly collapsed = computed(() => this._layoutService.layoutState().staticMenuDesktopInactive && this._layoutService.isDesktop());

    // Tìm theo tên mục và tên tab, không phân biệt dấu / hoa thường
    readonly searchResults = computed(() => {
        const keyword = normalize(this.query().trim());
        if (!keyword) return null;
        return this.menu.groups
            .flatMap((group) => group.items)
            .filter((entry) => [entry.label, ...entry.visibleTabs.map((tab) => tab.label)].some((text) => normalize(text).includes(keyword)));
    });

    constructor() {
        // Mỗi lần đổi màn: mở lại phân hệ chứa màn đó nếu đang đóng, xoá ô tìm, cuộn mục sáng vào tầm nhìn
        effect(() => {
            const label = this.menu.activeEntry()?.group.label;
            untracked(() => {
                if (label && this.closedGroups().has(label)) this.toggleGroup(label);
                this.query.set('');
            });
            setTimeout(() => this.scrollToActiveItem());
        });
    }

    toggleGroup(label: string) {
        const closed = new Set(this.closedGroups());
        if (!closed.delete(label)) closed.add(label);
        this.closedGroups.set(closed);
        localStorage.setItem(CLOSED_GROUPS_STORAGE_KEY, JSON.stringify([...closed]));
    }

    isOpen(label: string | null) {
        return label === null || this.collapsed() || !this.closedGroups().has(label);
    }

    hasActive(items: VisibleMenuEntry[]) {
        return items.some((entry) => this.menu.isActive(entry));
    }

    @HostListener('document:keydown', ['$event'])
    focusSearch(event: KeyboardEvent) {
        if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
            event.preventDefault();
            this._searchInput()?.nativeElement.focus();
        }
    }

    onSearchKeydown(event: KeyboardEvent) {
        if (event.key === 'Escape') {
            this.query.set('');
            (event.target as HTMLInputElement).blur();
        }
    }

    // Cuộn riêng vùng menu (host có overflow-y) để mục sáng lọt vào tầm nhìn; không dùng scrollIntoView vì nó có thể cuộn cả trang
    private scrollToActiveItem() {
        if (this.collapsed()) return;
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
}

const CLOSED_GROUPS_STORAGE_KEY = 'kho_menu_closed_groups';

function readClosedGroups() {
    try {
        const saved = JSON.parse(localStorage.getItem(CLOSED_GROUPS_STORAGE_KEY) ?? '[]');
        return new Set<string>(Array.isArray(saved) ? saved : []);
    } catch {
        return new Set<string>();
    }
}

function normalize(text: string) {
    return text.normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase();
}
