import { InjectionToken } from '@angular/core';

// Một màn trên menu; permission là một key hoặc mảng key, có một trong số đó là thấy
export interface AppMenuLink {
    label: string;
    routerLink: string;
    permission?: string | string[];
    // true: chỉ sáng khi đúng đường dẫn; mặc định sáng cả ở màn con (đường dẫn bắt đầu bằng routerLink + '/')
    exact?: boolean;
    // Đường dẫn khác cũng tính là thuộc màn này (màn con không nằm dưới routerLink)
    match?: string[];
}

// Mục menu: hoặc trỏ thẳng một màn, hoặc gom nhiều màn cùng loại dữ liệu thành các tab (vào tab đầu tiên được quyền)
export interface AppMenuEntry {
    label: string;
    icon: string;
    routerLink?: string;
    permission?: string | string[];
    exact?: boolean;
    tabs?: AppMenuLink[];
}

// Phân hệ; label null là các mục chung đứng trên cùng, không có tiêu đề
export interface AppMenuGroup {
    label: string | null;
    items: AppMenuEntry[];
}

export const APP_MENU = new InjectionToken<AppMenuGroup[]>('APP_MENU');

export interface LayoutConfig {
    menuMode: string;
}

export interface LayoutState {
    staticMenuDesktopInactive: boolean;
    overlayMenuActive: boolean;
    mobileMenuActive: boolean;
    menuHoverActive: boolean;
    activePath: string | null;
}
