namespace kho.be.shared.Constants.Core
{
    public static class AuditLogConstants
    {
        public const string ACTION_TYPE_CREATE = "Create";
        public const string ACTION_TYPE_UPDATE = "Update";
        public const string ACTION_TYPE_DELETE = "Delete";
        public const string ACTION_TYPE_LOGIN = "Login";

        public const string ACTION_LOGIN = "Đăng nhập";
        public const string ACTION_LOGIN_FAILED = "Đăng nhập thất bại";

        public const string ACTION_USER_CREATE = "Tạo người dùng";
        public const string ACTION_USER_UPDATE = "Cập nhật người dùng";
        public const string ACTION_USER_DELETE = "Xóa người dùng";
        public const string ACTION_USER_CHANGE_PASSWORD = "Đổi mật khẩu";
        public const string ACTION_USER_UPDATE_ROLE = "Cập nhật vai trò của người dùng";

        public const string ACTION_ROLE_CREATE = "Tạo vai trò";
        public const string ACTION_ROLE_UPDATE = "Cập nhật vai trò";
        public const string ACTION_ROLE_DELETE = "Xóa vai trò";
        public const string ACTION_ROLE_UPDATE_PERMISSION = "Cập nhật quyền của vai trò";

        public const string ACTION_AGENCY_CREATE = "Thêm cơ quan nộp";
        public const string ACTION_AGENCY_UPDATE = "Cập nhật cơ quan nộp";
        public const string ACTION_AGENCY_CHANGE_STATUS = "Đổi trạng thái cơ quan nộp";

        public const string ACTION_TEMPLATE_CREATE = "Tạo mẫu chữ ký";
        public const string ACTION_TEMPLATE_UPDATE = "Cập nhật mẫu chữ ký";
        public const string ACTION_TEMPLATE_UPDATE_CONFIG = "Cập nhật cấu hình mẫu chữ ký";
        public const string ACTION_TEMPLATE_DELETE = "Xóa mẫu chữ ký";

        public const string ACTION_SIGNING_BATCH_CREATE = "Tạo lô ký";
        public const string ACTION_SIGNING_BATCH_ADD_FILES = "Thêm file vào lô ký";
        public const string ACTION_SIGNING_BATCH_REMOVE_FILE = "Xóa file khỏi lô ký";
        public const string ACTION_SIGNING_BATCH_OPEN_SESSION = "Mở phiên ký";
        public const string ACTION_SIGNING_BATCH_START = "Bắt đầu ký lô";
        public const string ACTION_SIGNING_BATCH_PAUSE = "Tạm dừng lô ký";
        public const string ACTION_SIGNING_BATCH_CANCEL = "Hủy lô ký";
        public const string ACTION_SIGNING_BATCH_DELETE = "Xóa lô ký";

        public const string ACTION_PACKAGE_SESSION_CREATE = "Tạo phiên đóng gói";
        public const string ACTION_PACKAGE_SESSION_ADD_FILES = "Tải file lên phiên đóng gói";
        public const string ACTION_PACKAGE_SESSION_START = "Bắt đầu kiểm phiên đóng gói";
        public const string ACTION_PACKAGE_SESSION_CANCEL = "Hủy phiên đóng gói";
        public const string ACTION_PACKAGE_SESSION_BUILD = "Dựng gói TT05";

        public const string ACTION_SEED_ROLE = "Khởi tạo vai trò mặc định";
        public const string ACTION_SEED_PERMISSION = "Đồng bộ danh sách quyền";
        public const string ACTION_SEED_USER = "Khởi tạo tài khoản quản trị mặc định";
        public const string ACTION_SEED_ROLE_PERMISSION = "Khởi tạo quyền cho vai trò mặc định";
        public const string ACTION_SEED_PACKAGING = "Khởi tạo cấu hình đóng gói";
        public const string ACTION_SEED_DOCUMENT_TYPE = "Khởi tạo loại văn bản và trường";

        public const string ACTION_DOCUMENT_TYPE_UPDATE = "Cập nhật loại văn bản";
        public const string ACTION_SEED_BUSINESS_RULE = "Khởi tạo quy tắc nghiệp vụ và quy tắc ngày lễ";
        public const string ACTION_BUSINESS_RULE_UPDATE = "Cập nhật quy tắc nghiệp vụ";
        public const string ACTION_HOLIDAY_GENERATE = "Sinh lịch nghỉ";
        public const string ACTION_HOLIDAY_UPDATE = "Cập nhật lịch nghỉ";
        public const string ACTION_HOLIDAY_CONFIRM = "Xác nhận lịch nghỉ";
        public const string ACTION_HOLIDAY_RULE_UPDATE = "Cập nhật quy tắc ngày lễ";
        public const string ACTION_HOLIDAY_SETTING_UPDATE = "Cập nhật cài đặt sinh lịch nghỉ";
        public const string ACTION_SEED_FORM_TEMPLATE = "Khởi tạo biểu mẫu";
        public const string ACTION_FORM_TEMPLATE_UPDATE = "Cập nhật ô chữ biểu mẫu";

        public const string ACTION_FONDS_UPDATE = "Cập nhật phông lưu trữ";
        public const string ACTION_SUBMISSION_REGISTRATION_UPDATE = "Cập nhật đăng ký nộp";
        public const string ACTION_SUBMISSION_REGISTRATION_REVIEW = "Xét đăng ký nộp";
        public const string ACTION_SUBMISSION_PACKAGE = "Nộp gói thu nộp";
        public const string ACTION_SUBMISSION_ATTACHMENT = "Tài liệu kèm theo hồ sơ nộp";
        public const string ACTION_SUBMISSION_HANDOVER = "Biên bản thu nộp trực tiếp";
        public const string ACTION_SUBMISSION_RECEIVE = "Tiếp nhận, xử lý nghiệp vụ thu nộp";
        public const string ACTION_SUBMISSION_APPROVAL = "Phê duyệt thu nộp";
        public const string ACTION_SUBMISSION_REPORT = "Báo cáo thu nộp";
        public const string ACTION_SUBMISSION_DUE_REMIND = "Nhắc hạn nộp lưu trữ lịch sử";
        public const string ACTION_FONDS_CLOSE = "Đóng phông lưu trữ";
        public const string ACTION_ARCHIVE_IMPORT = "Nạp gói vào kho";
        public const string ACTION_ARCHIVE_DUPLICATE_DECIDE = "Quyết hồ sơ trùng";
        public const string ACTION_ARCHIVE_ACCESSION_DELETE = "Xoá lần nộp lỗi";
        public const string ACTION_ARCHIVE_DOSSIER_EDIT = "Sửa đặc tả hồ sơ";
        public const string ACTION_ARCHIVE_DOCUMENT_EDIT = "Sửa đặc tả văn bản";
        public const string ACTION_ARCHIVE_EDIT_RESTORE = "Khôi phục đặc tả";
        public const string ACTION_TOPIC_UPDATE = "Cập nhật chuyên đề";
        public const string ACTION_ARCHIVE_FILE_LINK_SET = "Đặt hồ sơ gốc";
        public const string ACTION_ARCHIVE_DOSSIER_MOVE_GROUP = "Chuyển nhóm hồ sơ";
        public const string ACTION_INTEGRITY_CHECK_UPDATE = "Cập nhật kiểm tra tài liệu";
        public const string ACTION_BACKUP = "Sao lưu dữ liệu";
        public const string ACTION_BACKUP_INCIDENT = "Sự cố và phục hồi";
        public const string ACTION_SIGNATURE_CHECK = "Kiểm chữ ký số";
        public const string ACTION_SEARCH_INDEX_REBUILD = "Dựng lại chỉ mục tìm kiếm";
        public const string ACTION_STORAGE_MEDIUM_UPDATE = "Cập nhật sổ phương tiện lưu trữ";
        public const string ACTION_PUBLISH_UPDATE = "Cập nhật công bố tài liệu";
        public const string ACTION_DISPOSAL_LIST_SCAN = "Quét danh mục tài liệu hết giá trị";
        public const string ACTION_DISPOSAL_LIST_UPDATE = "Cập nhật danh mục tài liệu hết giá trị";
        public const string ACTION_DISPOSAL_PROPOSAL = "Đề nghị huỷ tài liệu";

        public const string SOURCE_SYSTEM = "System";
        public const string SYSTEM_USER = "system";
    }
}
