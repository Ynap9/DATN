import { IsActiveMatchOptions } from '@angular/router';
import { MenuItem } from 'primeng/api';
import { BACKGROUND_TASK_URL } from '@/shared/constants/background-task.constants';
import { COST_URL } from '@/shared/constants/cost.constants';
import { METADATA_URL } from '@/shared/constants/document-type.constants';
import { PACKAGE_CONFIG_URL, PACKAGE_SESSION_URL } from '@/shared/constants/package-session.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { PROJECT_AI_CONFIG_URL } from '@/shared/constants/project-ai-config.constants';
import { PROJECT_DEADLINE_URL } from '@/shared/constants/project-deadline.constants';

// Mục có màn con (chi tiết, báo cáo, nhập liệu…) vẫn sáng khi đang ở màn con; mặc định của menu là khớp đúng đường dẫn
const ACTIVE_WITH_CHILD_ROUTES: IsActiveMatchOptions = {
    paths: 'subset',
    queryParams: 'ignored',
    matrixParams: 'ignored',
    fragment: 'ignored',
};

export const APP_MENU_ITEMS: MenuItem[] = [
    {
        label: 'Tổng quan',
        items: [{ label: 'Trang chủ', icon: 'pi pi-home', routerLink: ['/sohoa'] }],
    },
    {
        label: 'Hồ sơ thi công',
        items: [
            {
                label: 'Dự án',
                icon: 'pi pi-building',
                routerLink: ['/sohoa/construction/project'],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: PermissionConstants.FUNCTION_PROJECT_VIEW,
            },
            { label: 'Hạn dự án', icon: 'pi pi-calendar-clock', routerLink: [PROJECT_DEADLINE_URL], permission: PermissionConstants.FUNCTION_PROJECT_DEADLINE },
            {
                label: 'Metadata',
                icon: 'pi pi-table',
                routerLink: [METADATA_URL],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: PermissionConstants.FUNCTION_DOCUMENT_TYPE_VIEW,
            },
            {
                label: 'Nhập / Xuất dữ liệu',
                icon: 'pi pi-file-import',
                routerLink: ['/sohoa/construction/data-transfer'],
                permission: [PermissionConstants.FUNCTION_SUBMISSION_IMPORT, PermissionConstants.FUNCTION_SUBMISSION_EXPORT],
            },
        ],
    },
    {
        label: 'Ký số',
        items: [
            {
                label: 'Mẫu chữ ký',
                icon: 'pi pi-pen-to-square',
                routerLink: ['/sohoa/digital-signature/template'],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: [PermissionConstants.MENU_TEMPLATE, PermissionConstants.FUNCTION_TEMPLATE_VIEW],
            },
            { label: 'Ký số', icon: 'pi pi-signature', routerLink: ['/sohoa/digital-signature/signing-batch'], permission: PermissionConstants.MENU_SIGNING_BATCH },
            { label: 'Lịch sử ký số', icon: 'pi pi-history', routerLink: ['/sohoa/digital-signature/signing-batch-list'], permission: PermissionConstants.MENU_SIGNING_BATCH },
            { label: 'Kiểm tra chữ ký', icon: 'pi pi-shield', routerLink: ['/sohoa/digital-signature/signature-check'], permission: PermissionConstants.FUNCTION_DIGITAL_SIGNATURE_VERIFY },
        ],
    },
    {
        label: 'Đóng gói',
        items: [
            { label: 'Cấu hình đóng gói', icon: 'pi pi-box', routerLink: [PACKAGE_CONFIG_URL], permission: PermissionConstants.FUNCTION_PACKAGE_CONFIG_VIEW },
            { label: 'Kiểm tra & đóng gói', icon: 'pi pi-check-square', routerLink: [PACKAGE_SESSION_URL], permission: [PermissionConstants.MENU_PACKAGE_BUILD, PermissionConstants.FUNCTION_PACKAGE_BUILD] },
        ],
    },
    {
        label: 'Vận hành',
        items: [
            { label: 'Nhóm nhân viên', icon: 'pi pi-users', routerLink: ['/sohoa/operation/staff-group'], permission: PermissionConstants.MENU_OPERATION_STAFF_GROUP },
            { label: 'Thành viên dự án', icon: 'pi pi-id-card', routerLink: ['/sohoa/operation/project-member'], permission: [PermissionConstants.MENU_OPERATION_PROJECT_MEMBER, PermissionConstants.FUNCTION_PROJECT_MEMBER_MANAGE] },
            { label: 'Chia phiếu', icon: 'pi pi-send', routerLink: ['/sohoa/operation/assignment'], permission: [PermissionConstants.MENU_OPERATION_ASSIGNMENT, PermissionConstants.FUNCTION_ASSIGNMENT_MANAGE] },
            { label: 'Tiền công', icon: 'pi pi-wallet', routerLink: ['/sohoa/operation/wage'], permission: PermissionConstants.FUNCTION_WAGE_VIEW },
            { label: 'Chi phí', icon: 'pi pi-chart-bar', routerLink: [COST_URL], permission: PermissionConstants.FUNCTION_DASHBOARD_VIEW },
        ],
    },
    {
        label: 'AI',
        items: [
            {
                label: 'Nhà cung cấp AI',
                icon: 'pi pi-microchip-ai',
                routerLink: ['/sohoa/ai/provider'],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: [PermissionConstants.MENU_AI_PROVIDER, PermissionConstants.FUNCTION_AI_PROVIDER_VIEW],
            },
            {
                label: 'Cấu hình OCR dự án',
                icon: 'pi pi-sliders-h',
                routerLink: [PROJECT_AI_CONFIG_URL],
                permission: PermissionConstants.FUNCTION_AI_PROJECT_CONFIG_VIEW,
            },
        ],
    },
    {
        label: 'Quản trị',
        items: [
            { label: 'Người dùng', icon: 'pi pi-user', routerLink: ['/sohoa/auth/user'], permission: PermissionConstants.MENU_AUTH },
            { label: 'Vai trò và phân quyền', icon: 'pi pi-shield', routerLink: ['/sohoa/auth/role'], permission: PermissionConstants.MENU_AUTH },
            { label: 'Nhật ký hệ thống', icon: 'pi pi-history', routerLink: ['/sohoa/core/audit-log'], permission: PermissionConstants.FUNCTION_AUDIT_LOG_VIEW },
            { label: 'Cấu hình', icon: 'pi pi-cog', routerLink: ['/sohoa/construction/project-config'], permission: PermissionConstants.MENU_PROJECT_CONFIG },
        ],
    },
    {
        label: 'Hệ thống',
        items: [{ label: 'Tiến độ xử lý', icon: 'pi pi-sync', routerLink: [BACKGROUND_TASK_URL], permission: PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW }],
    },
];
