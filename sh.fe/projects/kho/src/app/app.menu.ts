import { AppMenuGroup } from '@/core/layout/model/layout.models';
import { ACCESS_LOG_URL } from '@/shared/constants/access-log.constants';
import { ARCHIVE_DATA_LABEL, ARCHIVE_DOCUMENT_URL, ARCHIVE_DOSSIER_URL, ARCHIVE_INTEGRITY_URL, ARCHIVE_STORAGE_MEDIUM_URL, ARCHIVE_TOPIC_URL, FONDS_URL } from '@/shared/constants/archive.constants';
import { ARCHIVE_SIGNATURE_CHECK_URL } from '@/shared/constants/archive-signature-check.constants';
import { ARCHIVE_BACKUP_URL } from '@/shared/constants/backup.constants';
import { BACKGROUND_TASK_URL } from '@/shared/constants/background-task.constants';
import { AGENCY_URL, BUSINESS_RULE_URL, DOCUMENT_TYPE_URL, FORM_TEMPLATE_URL } from '@/shared/constants/category.constants';
import { DISPOSAL_LIST_URL, DISPOSAL_PROPOSAL_URL } from '@/shared/constants/disposal.constants';
import { SIGNATURE_CHECK_URL, SIGNING_BATCH_LIST_URL, SIGNING_BATCH_URL, TEMPLATE_URL } from '@/shared/constants/digital-signature.constants';
import { PACKAGE_CONFIG_URL, PACKAGE_SESSION_URL } from '@/shared/constants/package-session.constants';
import { PermissionConstants } from '@/shared/constants/permission.constants';
import { SEARCH_INDEX_URL } from '@/shared/constants/search-index.constants';
import { SEARCH_KEYWORD_URL } from '@/shared/constants/search-keyword.constants';
import { APPROVAL_URL, RECEIVE_URL, REGISTRATION_URL, SUBMISSION_DUE_URL } from '@/shared/constants/submission.constants';
import { USAGE_LEDGER_URL, USAGE_MY_REQUEST_URL, USAGE_PUBLISH_URL, USAGE_READER_URL, USAGE_REQUEST_URL, USAGE_SEARCH_URL, USAGE_TRACKING_URL } from '@/shared/constants/usage.constants';

// Menu theo phân hệ (mặc định mở hết, đóng / mở được từng phân hệ); màn cùng loại dữ liệu gom vào một mục, chuyển bằng tab trên đầu màn
export const APP_MENU_ITEMS: AppMenuGroup[] = [
    {
        label: null,
        items: [
            { label: 'Trang chủ', icon: 'pi pi-home', routerLink: '/kho', exact: true },
            {
                label: 'Theo dõi hạn',
                icon: 'pi pi-clock',
                routerLink: USAGE_TRACKING_URL,
                permission: [PermissionConstants.MENU_TRACKING, PermissionConstants.FUNCTION_TRACKING_VIEW],
            },
        ],
    },
    {
        label: 'Thu nộp',
        items: [
            {
                label: 'Đăng ký nộp',
                icon: 'pi pi-file-import',
                tabs: [
                    {
                        label: 'Đăng ký nộp',
                        routerLink: REGISTRATION_URL,
                        permission: [
                            PermissionConstants.MENU_SUBMISSION_REGISTRATION,
                            PermissionConstants.FUNCTION_REGISTRATION_SUBMIT,
                            PermissionConstants.FUNCTION_REGISTRATION_VIEW,
                        ],
                    },
                    { label: 'Nguồn nộp đến hạn', routerLink: SUBMISSION_DUE_URL, permission: [PermissionConstants.MENU_SUBMISSION_DUE, PermissionConstants.FUNCTION_SUBMISSION_DUE_VIEW] },
                ],
            },
            {
                label: 'Tiếp nhận',
                icon: 'pi pi-check-square',
                routerLink: RECEIVE_URL,
                permission: [PermissionConstants.MENU_SUBMISSION_REGISTRATION, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE],
            },
            { label: 'Phê duyệt', icon: 'pi pi-check-circle', routerLink: APPROVAL_URL, permission: PermissionConstants.FUNCTION_SUBMISSION_APPROVE },
        ],
    },
    {
        label: 'Lưu trữ',
        items: [
            {
                // Một lối vào đi theo cấp Phông → Hồ sơ → Văn bản; hồ sơ và văn bản là cấp con của phông, không có mục riêng
                label: ARCHIVE_DATA_LABEL,
                icon: 'pi pi-folder',
                tabs: [
                    {
                        label: 'Phông',
                        routerLink: FONDS_URL,
                        permission: [PermissionConstants.MENU_FONDS, PermissionConstants.FUNCTION_FONDS_VIEW, PermissionConstants.MENU_DOSSIER, PermissionConstants.FUNCTION_ARCHIVE_VIEW],
                        match: [ARCHIVE_DOSSIER_URL, ARCHIVE_DOCUMENT_URL],
                    },
                    { label: 'Tìm văn bản', routerLink: ARCHIVE_DOCUMENT_URL, permission: [PermissionConstants.MENU_DOCUMENT, PermissionConstants.FUNCTION_ARCHIVE_VIEW] },
                    { label: 'Chuyên đề', routerLink: ARCHIVE_TOPIC_URL, permission: [PermissionConstants.MENU_TOPIC, PermissionConstants.FUNCTION_TOPIC_VIEW] },
                ],
            },
            {
                label: 'Bảo quản',
                icon: 'pi pi-shield',
                tabs: [
                    { label: 'Kiểm tra tài liệu', routerLink: ARCHIVE_INTEGRITY_URL, permission: [PermissionConstants.MENU_INTEGRITY, PermissionConstants.FUNCTION_INTEGRITY_VIEW] },
                    {
                        label: 'Kiểm chữ ký định kỳ',
                        routerLink: ARCHIVE_SIGNATURE_CHECK_URL,
                        permission: [PermissionConstants.MENU_SIGNATURE_CHECK, PermissionConstants.FUNCTION_SIGNATURE_CHECK_VIEW],
                    },
                    { label: 'Sao lưu', routerLink: ARCHIVE_BACKUP_URL, permission: [PermissionConstants.MENU_BACKUP, PermissionConstants.FUNCTION_BACKUP_VIEW] },
                    {
                        label: 'Sổ phương tiện',
                        routerLink: ARCHIVE_STORAGE_MEDIUM_URL,
                        permission: [PermissionConstants.MENU_STORAGE_MEDIUM, PermissionConstants.FUNCTION_STORAGE_MEDIUM_VIEW],
                    },
                ],
            },
            {
                label: 'Hủy tài liệu',
                icon: 'pi pi-trash',
                tabs: [
                    {
                        label: 'Danh mục hết giá trị',
                        routerLink: DISPOSAL_LIST_URL,
                        permission: [PermissionConstants.MENU_DISPOSAL_LIST, PermissionConstants.FUNCTION_DISPOSAL_LIST_VIEW],
                    },
                    { label: 'Đề nghị hủy', routerLink: DISPOSAL_PROPOSAL_URL, permission: [PermissionConstants.MENU_DISPOSAL, PermissionConstants.FUNCTION_DISPOSAL_VIEW] },
                ],
            },
        ],
    },
    {
        label: 'Khai thác',
        items: [
            { label: 'Tra cứu', icon: 'pi pi-search', routerLink: USAGE_SEARCH_URL, permission: [PermissionConstants.MENU_SEARCH, PermissionConstants.FUNCTION_SEARCH] },
            { label: 'Phiếu của tôi', icon: 'pi pi-inbox', routerLink: USAGE_MY_REQUEST_URL, permission: PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE },
            {
                label: 'Độc giả và phiếu',
                icon: 'pi pi-id-card',
                tabs: [
                    {
                        label: 'Phiếu yêu cầu',
                        routerLink: USAGE_REQUEST_URL,
                        permission: [
                            PermissionConstants.MENU_USAGE_REQUEST,
                            PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW,
                            PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE,
                            PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE,
                            PermissionConstants.FUNCTION_INFO_APPROVE,
                        ],
                    },
                    {
                        label: 'Độc giả',
                        routerLink: USAGE_READER_URL,
                        permission: [PermissionConstants.MENU_READER, PermissionConstants.FUNCTION_READER_VIEW, PermissionConstants.FUNCTION_READER_APPROVE],
                    },
                ],
            },
            { label: 'Công bố', icon: 'pi pi-megaphone', routerLink: USAGE_PUBLISH_URL, permission: [PermissionConstants.MENU_PUBLISH, PermissionConstants.FUNCTION_PUBLISH_VIEW] },
            {
                label: 'Sổ và nhật ký',
                icon: 'pi pi-book',
                tabs: [
                    { label: 'Sổ', routerLink: USAGE_LEDGER_URL, permission: [PermissionConstants.MENU_LEDGER, PermissionConstants.FUNCTION_LEDGER_VIEW] },
                    { label: 'Nhật ký truy cập', routerLink: ACCESS_LOG_URL, permission: [PermissionConstants.MENU_ACCESS_LOG, PermissionConstants.FUNCTION_ACCESS_LOG_VIEW] },
                    { label: 'Từ khoá đã tìm', routerLink: SEARCH_KEYWORD_URL, permission: [PermissionConstants.MENU_ACCESS_LOG, PermissionConstants.FUNCTION_ACCESS_LOG_VIEW] },
                ],
            },
        ],
    },
    {
        label: 'Ký số',
        items: [
            { label: 'Ký số', icon: 'pi pi-pen-to-square', routerLink: SIGNING_BATCH_URL, permission: [PermissionConstants.MENU_SIGNING_BATCH, PermissionConstants.FUNCTION_SYSTEM_SIGN] },
            {
                label: 'Lịch sử ký số',
                icon: 'pi pi-history',
                routerLink: SIGNING_BATCH_LIST_URL,
                permission: [PermissionConstants.MENU_SIGNING_BATCH, PermissionConstants.FUNCTION_SYSTEM_SIGN],
            },
            {
                label: 'Mẫu chữ ký',
                icon: 'pi pi-file-edit',
                routerLink: TEMPLATE_URL,
                permission: [PermissionConstants.MENU_TEMPLATE, PermissionConstants.FUNCTION_TEMPLATE_VIEW, PermissionConstants.FUNCTION_SYSTEM_SIGN],
            },
            { label: 'Kiểm tra chữ ký', icon: 'pi pi-verified', routerLink: SIGNATURE_CHECK_URL, permission: PermissionConstants.FUNCTION_DIGITAL_SIGNATURE_VERIFY },
        ],
    },
    {
        label: 'Đóng gói',
        items: [
            {
                label: 'Kiểm tra & đóng gói',
                icon: 'pi pi-box',
                routerLink: PACKAGE_SESSION_URL,
                permission: [PermissionConstants.MENU_PACKAGE_BUILD, PermissionConstants.FUNCTION_PACKAGE_BUILD],
            },
            { label: 'Cấu hình đóng gói', icon: 'pi pi-sliders-h', routerLink: PACKAGE_CONFIG_URL, permission: PermissionConstants.FUNCTION_PACKAGE_CONFIG_VIEW },
        ],
    },
    {
        label: 'Hệ thống',
        items: [
            {
                label: 'Danh mục',
                icon: 'pi pi-list',
                tabs: [
                    { label: 'Cơ quan nộp', routerLink: AGENCY_URL, permission: [PermissionConstants.MENU_AGENCY, PermissionConstants.FUNCTION_AGENCY_VIEW] },
                    { label: 'Loại tài liệu', routerLink: DOCUMENT_TYPE_URL, permission: [PermissionConstants.MENU_DOCUMENT_TYPE, PermissionConstants.FUNCTION_DOCUMENT_TYPE_VIEW] },
                    { label: 'Biểu mẫu', routerLink: FORM_TEMPLATE_URL, permission: [PermissionConstants.MENU_FORM_TEMPLATE, PermissionConstants.FUNCTION_FORM_TEMPLATE_VIEW] },
                    { label: 'Quy tắc nghiệp vụ', routerLink: BUSINESS_RULE_URL, permission: [PermissionConstants.MENU_RULE, PermissionConstants.FUNCTION_RULE_VIEW] },
                ],
            },
            {
                label: 'Quản trị',
                icon: 'pi pi-users',
                tabs: [
                    { label: 'Người dùng', routerLink: '/kho/auth/user', permission: PermissionConstants.MENU_AUTH },
                    { label: 'Vai trò và phân quyền', routerLink: '/kho/auth/role', permission: PermissionConstants.MENU_AUTH },
                    { label: 'Nhật ký hệ thống', routerLink: '/kho/core/audit-log', permission: PermissionConstants.FUNCTION_AUDIT_LOG_VIEW },
                    { label: 'Tiến độ xử lý', routerLink: BACKGROUND_TASK_URL, permission: PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW },
                    { label: 'Chỉ mục tìm kiếm', routerLink: SEARCH_INDEX_URL, permission: PermissionConstants.FUNCTION_SEARCH_INDEX_MANAGE },
                ],
            },
        ],
    },
];
