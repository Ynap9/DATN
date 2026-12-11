import { computed, Injectable, signal } from '@angular/core';
import { LayoutConfig, LayoutState } from '../model/layout.models';


@Injectable({
    providedIn: 'root',
})
export class LayoutService {
    layoutConfig = signal<LayoutConfig>({
        menuMode: 'static'
    });

    layoutState = signal<LayoutState>({
        staticMenuDesktopInactive: false,
        overlayMenuActive: false,
        mobileMenuActive: false,
        menuHoverActive: false,
        activePath: null
    });

    isOverlay = computed(() => this.layoutConfig().menuMode === 'overlay');

    onMenuToggle() {
        if (this.isOverlay()) {
            this.layoutState.update((prev) => ({ ...prev, overlayMenuActive: !this.layoutState().overlayMenuActive }));
        }

        if (this.isDesktop()) {
            this.layoutState.update((prev) => ({ ...prev, staticMenuDesktopInactive: !this.layoutState().staticMenuDesktopInactive }));
        } else {
            this.layoutState.update((prev) => ({ ...prev, mobileMenuActive: !this.layoutState().mobileMenuActive }));
        }
    }

    isDesktop() {
        return window.innerWidth > 991;
    }
}
