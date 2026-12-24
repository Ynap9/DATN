import { Component, computed, effect, ElementRef, HostListener, inject } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { filter, Subject, takeUntil } from 'rxjs';
import { LayoutService } from '../service/layout.service';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AppMenu } from '../app-menu/app-menu';
import { AuthService } from '@/core/auth/service/auth.service';
import { SharedService } from '@/services/shared.service';
import { ChangePasswordFormComponent } from '@/features/auth/user/change-password-form/change-password-form.component';
import { MyProfileFormComponent } from '@/features/auth/user/my-profile-form/my-profile-form.component';
import { DialogService } from 'primeng/dynamicdialog';

@Component({
  selector: 'app-sidebar',
  imports: [CommonModule, RouterLink, RouterLinkActive, AppMenu],
  templateUrl: './app-sidebar.html',
  styleUrl: './app-sidebar.scss',
})
export class AppSidebar {
    layoutService = inject(LayoutService);

    router = inject(Router);

    el = inject(ElementRef);

    private readonly _authService = inject(AuthService);

    private readonly _sharedService = inject(SharedService);

    private readonly _dialogService = inject(DialogService);

    userMenuOpen = false;

    collapsed = computed(
        () => this.layoutService.layoutState().staticMenuDesktopInactive && this.layoutService.isDesktop()
    );

    private outsideClickListener: ((event: MouseEvent) => void) | null = null;

    private destroy$ = new Subject<void>();

    constructor() {
        effect(() => {
            const state = this.layoutService.layoutState();

            if (this.layoutService.isDesktop()) {
                if (state.overlayMenuActive) {
                    this.bindOutsideClickListener();
                } else {
                    this.unbindOutsideClickListener();
                }
            } else {
                if (state.mobileMenuActive) {
                    this.bindOutsideClickListener();
                } else {
                    this.unbindOutsideClickListener();
                }
            }
        });
    }

    ngOnInit() {
        this.router.events
            .pipe(
                filter((event) => event instanceof NavigationEnd),
                takeUntil(this.destroy$)
            )
            .subscribe((event) => {
                const navEvent = event as NavigationEnd;
                this.onRouteChange(navEvent.urlAfterRedirects);
            });

        this.onRouteChange(this.router.url);
    }

    ngOnDestroy() {
        this.destroy$.next();
        this.destroy$.complete();
        this.unbindOutsideClickListener();
    }

    get displayName(): string {
        const user = this._sharedService.currentUser;
        return user?.fullName || user?.userName || '';
    }

    get userInitial(): string {
        return this.displayName.trim().charAt(0).toUpperCase();
    }

    toggleMenu() {
        this.layoutService.onMenuToggle();
    }

    toggleUserMenu(event: Event) {
        event.stopPropagation();
        this.userMenuOpen = !this.userMenuOpen;
    }

    @HostListener('document:click')
    closeUserMenu() {
        if (this.userMenuOpen) this.userMenuOpen = false;
    }

    openMyProfile() {
        this.userMenuOpen = false;
        this._dialogService.open(MyProfileFormComponent, { header: 'Thông tin cá nhân', width: '28rem', modal: true, closable: true });
    }

    openChangePassword() {
        this.userMenuOpen = false;
        this._dialogService.open(ChangePasswordFormComponent, { header: 'Đổi mật khẩu', width: '28rem', modal: true, closable: true });
    }

    logout() {
        this.userMenuOpen = false;
        this._authService.logout();
    }

    private onRouteChange(path: string) {
        this.layoutService.layoutState.update((val) => ({
            ...val,
            activePath: path,
            overlayMenuActive: false,
            staticMenuMobileActive: false,
            mobileMenuActive: false,
            menuHoverActive: false
        }));
    }

    private bindOutsideClickListener() {
        if (!this.outsideClickListener) {
            this.outsideClickListener = (event: MouseEvent) => {
                if (this.isOutsideClicked(event)) {
                    this.layoutService.layoutState.update((val) => ({
                        ...val,
                        overlayMenuActive: false,
                        staticMenuMobileActive: false,
                        mobileMenuActive: false,
                        menuHoverActive: false
                    }));
                }
            };

            document.addEventListener('click', this.outsideClickListener);
        }
    }

    private unbindOutsideClickListener() {
        if (this.outsideClickListener) {
            document.removeEventListener('click', this.outsideClickListener);
            this.outsideClickListener = null;
        }
    }

    private isOutsideClicked(event: MouseEvent): boolean {
        const topbarButtonEl = document.querySelector('.layout-menu-button');
        const sidebarEl = this.el.nativeElement;

        return !(
            sidebarEl?.isSameNode(event.target as Node) ||
            sidebarEl?.contains(event.target as Node) ||
            topbarButtonEl?.isSameNode(event.target as Node) ||
            topbarButtonEl?.contains(event.target as Node)
        );
    }
}
