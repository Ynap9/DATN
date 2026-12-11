import { MenuItem } from 'primeng/api';
import { BACKGROUND_TASK_URL } from '@/shared/constants/background-task.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';

export const APP_MENU_ITEMS: MenuItem[] = [
    {
        label: 'Tổng quan',
        items: [{ label: 'Trang chủ', icon: 'pi pi-home', routerLink: ['/kho'] }],
    },
    {
        label: 'Quản trị',
        items: [
            { label: 'Người dùng', icon: 'pi pi-user', routerLink: ['/kho/auth/user'], permission: PermissionConstants.MENU_AUTH },
            { label: 'Vai trò và phân quyền', icon: 'pi pi-shield', routerLink: ['/kho/auth/role'], permission: PermissionConstants.MENU_AUTH },
            { label: 'Nhật ký hệ thống', icon: 'pi pi-history', routerLink: ['/kho/core/audit-log'], permission: PermissionConstants.FUNCTION_AUDIT_LOG_VIEW },
        ],
    },
    {
        label: 'Hệ thống',
        items: [{ label: 'Tiến độ xử lý', icon: 'pi pi-sync', routerLink: [BACKGROUND_TASK_URL], permission: PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW }],
    },
];
