import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MenuService } from '../service/menu.service';

// Hàng tab chuyển giữa các màn cùng một mục menu (Bảo quản, Danh mục…); chỉ hiện khi mục có từ 2 màn được quyền
@Component({
    selector: 'app-hub-tabs',
    imports: [RouterLink],
    template: `
        @if (menu.hubTabs(); as hub) {
        <nav class="hub-tabs" aria-label="Chuyển màn trong mục">
            @for (tab of hub.tabs; track tab.routerLink) {
            <a [routerLink]="tab.routerLink" [class.active]="tab === hub.active" [attr.aria-current]="tab === hub.active ? 'page' : null">{{ tab.label }}</a>
            }
        </nav>
        }
    `,
    styles: `
        .hub-tabs {
            display: flex;
            flex-wrap: wrap;
            gap: 6px;
            margin-bottom: 1rem;
        }

        a {
            display: inline-flex;
            align-items: center;
            height: 32px;
            padding: 0 14px;
            border: 1px solid var(--app-line);
            border-radius: 999px;
            background: var(--surface-0, #fff);
            font-size: 13px;
            font-weight: 500;
            color: var(--app-muted);
            text-decoration: none;
            transition: background-color 0.12s, color 0.12s, border-color 0.12s;

            &:hover {
                border-color: var(--app-accent);
                color: var(--app-accent-700);
            }

            &.active {
                background: var(--app-accent-700);
                border-color: var(--app-accent-700);
                color: #fff;
                font-weight: 600;
            }

            &:focus-visible {
                outline: 2px solid var(--app-accent);
                outline-offset: 2px;
            }
        }
    `,
})
export class AppHubTabs {
    readonly menu = inject(MenuService);
}
