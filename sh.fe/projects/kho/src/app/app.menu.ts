import { IsActiveMatchOptions } from '@angular/router';
import { MenuItem } from 'primeng/api';
import { ACCESS_LOG_URL } from '@/shared/constants/access-log.constants';
import { ARCHIVE_DOCUMENT_URL, ARCHIVE_DOSSIER_URL, ARCHIVE_INTEGRITY_URL, ARCHIVE_STORAGE_MEDIUM_URL, ARCHIVE_TOPIC_URL, FONDS_URL } from '@/shared/constants/archive.constants';
import { BACKGROUND_TASK_URL } from '@/shared/constants/background-task.constants';
import { AGENCY_URL, BUSINESS_RULE_URL, DOCUMENT_TYPE_URL, FORM_TEMPLATE_URL } from '@/shared/constants/category.constants';
import { DISPOSAL_LIST_URL } from '@/shared/constants/disposal.constants';
import { SIGNATURE_CHECK_URL, SIGNING_BATCH_LIST_URL, SIGNING_BATCH_URL, TEMPLATE_URL } from '@/shared/constants/digital-signature.constants';
import { PACKAGE_CONFIG_URL, PACKAGE_SESSION_URL } from '@/shared/constants/package-session.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { RECEIVE_URL, REGISTRATION_URL } from '@/shared/constants/submission.constants';
import { USAGE_PUBLISH_URL, USAGE_SEARCH_URL } from '@/shared/constants/usage.constants';

// Mục có màn con (chi tiết mẫu chữ ký) vẫn sáng khi đang ở màn con; mặc định của menu là khớp đúng đường dẫn
const ACTIVE_WITH_CHILD_ROUTES: IsActiveMatchOptions = {
    paths: 'subset',
    queryParams: 'ignored',
    matrixParams: 'ignored',
    fragment: 'ignored',
};

export const APP_MENU_ITEMS: MenuItem[] = [
    {
        label: 'Tổng quan',
        items: [{ label: 'Trang chủ', icon: 'pi pi-home', routerLink: ['/kho'] }],
    },
    {
        label: 'Thu nộp',
        items: [
            {
                label: 'Đăng ký nộp',
                icon: 'pi pi-inbox',
                routerLink: [REGISTRATION_URL],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: [
                    PermissionConstants.MENU_SUBMISSION_REGISTRATION,
                    PermissionConstants.FUNCTION_REGISTRATION_SUBMIT,
                    PermissionConstants.FUNCTION_REGISTRATION_VIEW,
                ],
            },
            {
                label: 'Tiếp nhận',
                icon: 'pi pi-check-square',
                routerLink: [RECEIVE_URL],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: [PermissionConstants.MENU_SUBMISSION_REGISTRATION, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE],
            },
        ],
    },
    {
        label: 'Tài liệu lưu trữ',
        items: [
            {
                label: 'Phông lưu trữ',
                icon: 'pi pi-folder',
                routerLink: [FONDS_URL],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: [PermissionConstants.MENU_FONDS, PermissionConstants.FUNCTION_FONDS_VIEW],
            },
            {
                label: 'Hồ sơ lưu trữ',
                icon: 'pi pi-list',
                routerLink: [ARCHIVE_DOSSIER_URL],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: [PermissionConstants.MENU_DOSSIER, PermissionConstants.FUNCTION_ARCHIVE_VIEW],
            },
            {
                label: 'Văn bản lưu trữ',
                icon: 'pi pi-file',
                routerLink: [ARCHIVE_DOCUMENT_URL],
                permission: [PermissionConstants.MENU_DOCUMENT, PermissionConstants.FUNCTION_ARCHIVE_VIEW],
            },
            {
                label: 'Chuyên đề',
                icon: 'pi pi-bookmark',
                routerLink: [ARCHIVE_TOPIC_URL],
                permission: [PermissionConstants.MENU_TOPIC, PermissionConstants.FUNCTION_TOPIC_VIEW],
            },
            {
                label: 'Kiểm tra tài liệu',
                icon: 'pi pi-shield',
                routerLink: [ARCHIVE_INTEGRITY_URL],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: [PermissionConstants.MENU_INTEGRITY, PermissionConstants.FUNCTION_INTEGRITY_VIEW],
            },
            {
                label: 'Sổ phương tiện',
                icon: 'pi pi-server',
                routerLink: [ARCHIVE_STORAGE_MEDIUM_URL],
                permission: [PermissionConstants.MENU_STORAGE_MEDIUM, PermissionConstants.FUNCTION_STORAGE_MEDIUM_VIEW],
            },
        ],
    },
    {
        label: 'Hủy tài liệu',
        items: [
            {
                label: 'Danh mục hết giá trị',
                icon: 'pi pi-trash',
                routerLink: [DISPOSAL_LIST_URL],
                permission: [PermissionConstants.MENU_DISPOSAL_LIST, PermissionConstants.FUNCTION_DISPOSAL_LIST_VIEW],
            },
        ],
    },
    {
        label: 'Khai thác',
        items: [
            {
                label: 'Tra cứu',
                icon: 'pi pi-search',
                routerLink: [USAGE_SEARCH_URL],
                permission: [PermissionConstants.MENU_SEARCH, PermissionConstants.FUNCTION_SEARCH],
            },
            {
                label: 'Công bố',
                icon: 'pi pi-megaphone',
                routerLink: [USAGE_PUBLISH_URL],
                permission: [PermissionConstants.MENU_PUBLISH, PermissionConstants.FUNCTION_PUBLISH_VIEW],
            },
            {
                label: 'Nhật ký truy cập',
                icon: 'pi pi-history',
                routerLink: [ACCESS_LOG_URL],
                permission: [PermissionConstants.MENU_ACCESS_LOG, PermissionConstants.FUNCTION_ACCESS_LOG_VIEW],
            },
        ],
    },
    {
        label: 'Ký số',
        items: [
            {
                label: 'Mẫu chữ ký',
                icon: 'pi pi-pen-to-square',
                routerLink: [TEMPLATE_URL],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: [PermissionConstants.MENU_TEMPLATE, PermissionConstants.FUNCTION_TEMPLATE_VIEW],
            },
            { label: 'Ký số', icon: 'pi pi-signature', routerLink: [SIGNING_BATCH_URL], permission: PermissionConstants.MENU_SIGNING_BATCH },
            { label: 'Lịch sử ký số', icon: 'pi pi-history', routerLink: [SIGNING_BATCH_LIST_URL], permission: PermissionConstants.MENU_SIGNING_BATCH },
            { label: 'Kiểm tra chữ ký', icon: 'pi pi-shield', routerLink: [SIGNATURE_CHECK_URL], permission: PermissionConstants.FUNCTION_DIGITAL_SIGNATURE_VERIFY },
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
        label: 'Danh mục',
        items: [
            {
                label: 'Cơ quan nộp',
                icon: 'pi pi-building',
                routerLink: [AGENCY_URL],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: [PermissionConstants.MENU_AGENCY, PermissionConstants.FUNCTION_AGENCY_VIEW],
            },
            {
                label: 'Loại tài liệu',
                icon: 'pi pi-list',
                routerLink: [DOCUMENT_TYPE_URL],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: [PermissionConstants.MENU_DOCUMENT_TYPE, PermissionConstants.FUNCTION_DOCUMENT_TYPE_VIEW],
            },
            {
                label: 'Biểu mẫu',
                icon: 'pi pi-file-edit',
                routerLink: [FORM_TEMPLATE_URL],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: [PermissionConstants.MENU_FORM_TEMPLATE, PermissionConstants.FUNCTION_FORM_TEMPLATE_VIEW],
            },
            {
                label: 'Quy tắc nghiệp vụ',
                icon: 'pi pi-sliders-h',
                routerLink: [BUSINESS_RULE_URL],
                routerLinkActiveOptions: ACTIVE_WITH_CHILD_ROUTES,
                permission: [PermissionConstants.MENU_RULE, PermissionConstants.FUNCTION_RULE_VIEW],
            },
        ],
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
