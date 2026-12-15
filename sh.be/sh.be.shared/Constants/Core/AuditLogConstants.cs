namespace sh.be.shared.Constants.Core
{
    public static class AuditLogConstants
    {
        public const string ACTION_TYPE_CREATE = "Create";
        public const string ACTION_TYPE_UPDATE = "Update";
        public const string ACTION_TYPE_DELETE = "Delete";
        public const string ACTION_TYPE_LOGIN = "Login";
        public const string ACTION_TYPE_EXPORT = "Export";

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

        public const string ACTION_DOCUMENT_TYPE_CREATE = "Tạo loại văn bản";
        public const string ACTION_DOCUMENT_TYPE_UPDATE = "Cập nhật loại văn bản";
        public const string ACTION_DOCUMENT_TYPE_DELETE = "Xóa loại văn bản";

        public const string ACTION_DOCUMENT_FIELD_CREATE = "Tạo trường của loại văn bản";
        public const string ACTION_DOCUMENT_FIELD_QUICK_CREATE = "Thêm nhanh trường của loại văn bản";
        public const string ACTION_DOCUMENT_FIELD_UPDATE = "Cập nhật trường của loại văn bản";
        public const string ACTION_DOCUMENT_FIELD_UPDATE_SETTING = "Cập nhật cấu hình trường của loại văn bản";
        public const string ACTION_DOCUMENT_FIELD_CHANGE_ORDER_TABLE_VIEW = "Cập nhật thứ tự hiển thị dạng bảng của trường";
        public const string ACTION_DOCUMENT_FIELD_CHANGE_ORDER_LIST_VIEW = "Cập nhật thứ tự hiển thị dạng danh sách của trường";
        public const string ACTION_DOCUMENT_FIELD_DELETE = "Xóa trường của loại văn bản";
        public const string ACTION_DOCUMENT_FIELD_QUICK_DELETE = "Xóa nhanh trường của loại văn bản";
        public const string ACTION_DOCUMENT_ENUM_CREATE = "Tạo danh mục của loại văn bản";
        public const string ACTION_DOCUMENT_ENUM_UPDATE = "Cập nhật danh mục của loại văn bản";
        public const string ACTION_DOCUMENT_ENUM_DELETE = "Xóa danh mục của loại văn bản";

        public const string ACTION_PROJECT_CREATE = "Tạo dự án";
        public const string ACTION_PROJECT_UPDATE = "Cập nhật dự án";
        public const string ACTION_PROJECT_DELETE = "Xóa dự án";
        public const string ACTION_PROJECT_EXPIRE = "Chuyển dự án sang hết hạn";
        public const string ACTION_PROJECT_DEADLINE_RUN = "Chạy kiểm tra hạn dự án";
        public const string ACTION_PROJECT_ACCEPTANCE_START = "Bắt đầu nghiệm thu";
        public const string ACTION_PROJECT_ACCEPTANCE_FINISH = "Hoàn tất nghiệm thu";
        public const string ACTION_PROJECT_ACCEPTANCE_REOPEN = "Trả dự án về đang triển khai";
        public const string ACTION_PROJECT_ACCEPTANCE_EXPIRE = "Chuyển hết hạn khi nghiệm thu";
        public const string ACTION_PROJECT_STORAGE_RELEASE_START = "Bắt đầu giải phóng kho dự án";
        public const string ACTION_PROJECT_STORAGE_RELEASE = "Giải phóng kho dự án";
        public static readonly IReadOnlyList<string> PROJECT_ACCEPTANCE_ACTIONS =
        [
            ACTION_PROJECT_ACCEPTANCE_START,
            ACTION_PROJECT_ACCEPTANCE_FINISH,
            ACTION_PROJECT_ACCEPTANCE_REOPEN,
            ACTION_PROJECT_ACCEPTANCE_EXPIRE,
        ];

        public const string ACTION_PROJECT_CONFIG_CREATE = "Tạo cấu hình dự án";
        public const string ACTION_PROJECT_CONFIG_UPDATE = "Cập nhật cấu hình dự án";
        public const string ACTION_PROJECT_CONFIG_DELETE = "Xóa cấu hình dự án";
        public const string ACTION_PROJECT_CONFIG_AUTHORIZE_GOOGLE = "Xác thực tài khoản Google cho cấu hình dự án";

        public const string ACTION_SUBMISSION_IMPORT_APPEND = "Import thêm mới văn bản từ Google Sheet";
        public const string ACTION_SUBMISSION_IMPORT_BLANK = "Import bổ sung dữ liệu trống từ Google Sheet";
        public const string ACTION_SUBMISSION_IMPORT_OVERWRITE = "Import ghi đè trường dữ liệu từ Google Sheet";
        public const string ACTION_SUBMISSION_IMPORT_FIELD_MAPPING = "Ghép cột import cho dự án";
        public const string ACTION_SUBMISSION_CHECK = "Kiểm tra văn bản";
        public const string ACTION_SUBMISSION_QA = "QA văn bản";
        public const string ACTION_SUBMISSION_DELETE = "Xóa văn bản";

        public const string ACTION_QA_SAMPLING_CONFIG_UPDATE = "Cập nhật cấu hình chấm mẫu";
        public const string ACTION_QA_TICKET_CREATE = "Giao phiếu QA";
        public const string ACTION_QA_TICKET_CONCLUDE = "Chốt phiếu QA";
        public const string ACTION_QA_TICKET_NEW_ROUND = "Bốc lại mẫu phiếu QA";
        public const string ACTION_QA_TICKET_CANCEL = "Huỷ phiếu QA";
        public const string ACTION_QA_TICKET_SAMPLE = "Bốc mẫu phiếu QA";
        public const string ACTION_QA_TICKET_WAITING = "Tạo phiếu chờ bốc mẫu";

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

        public const string ACTION_STAFF_GROUP_CREATE = "Tạo nhóm nhân viên";
        public const string ACTION_STAFF_GROUP_UPDATE = "Cập nhật nhóm nhân viên";
        public const string ACTION_STAFF_GROUP_DELETE = "Xóa nhóm nhân viên";
        public const string ACTION_STAFF_GROUP_ADD_MEMBERS = "Thêm thành viên nhóm nhân viên";
        public const string ACTION_STAFF_GROUP_REMOVE_MEMBERS = "Bỏ thành viên nhóm nhân viên";

        public const string ACTION_PROJECT_MEMBER_ADD = "Thêm thành viên dự án";
        public const string ACTION_PROJECT_MEMBER_UPDATE = "Cập nhật thành viên dự án";
        public const string ACTION_PROJECT_MEMBER_REMOVE = "Gỡ thành viên dự án";

        public const string ACTION_MEMBER_PRICE_UPDATE = "Cập nhật đơn giá thành viên";

        public const string ACTION_ASSIGNMENT_CREATE = "Giao phiếu";
        public const string ACTION_ASSIGNMENT_REVOKE = "Thu hồi phiếu";
        public const string ACTION_ASSIGNMENT_TRANSFER = "Chuyển phiếu";
        public const string ACTION_QA_REVIEWER_ASSIGN = "Phân QA chấm người nhập";
        public const string ACTION_QA_REVIEWER_UNASSIGN = "Bỏ phân QA của người nhập";
        public const string ACTION_ASSIGNMENT_RELEASE_TO_POOL = "Trả văn bản về pool";

        public const string ACTION_AI_PROVIDER_CREATE = "Tạo nhà cung cấp AI";
        public const string ACTION_AI_PROVIDER_UPDATE = "Cập nhật nhà cung cấp AI";
        public const string ACTION_AI_PROVIDER_DELETE = "Xóa nhà cung cấp AI";
        public const string ACTION_AI_PROVIDER_API_KEY = "Cập nhật API key nhà cung cấp AI";
        public const string ACTION_AI_PROVIDER_API_KEY_DOWNLOAD = "Tải API key nhà cung cấp AI";
        public const string ACTION_AI_MODEL_CREATE = "Tạo model AI";
        public const string ACTION_AI_MODEL_UPDATE = "Cập nhật model AI";
        public const string ACTION_AI_MODEL_DELETE = "Xóa model AI";
        public const string ACTION_PROJECT_AI_CONFIG_SAVE = "Lưu cấu hình AI của dự án";
        public const string ACTION_PROJECT_AI_CONFIG_DELETE = "Xóa cấu hình AI của dự án";
        public const string ACTION_PROJECT_AI_BUDGET_SAVE = "Đặt hạn mức token AI của dự án";
        public const string ACTION_AI_OCR_PROJECT_RUN = "Chạy OCR cả dự án";
        public const string ACTION_AI_OCR_OVERWRITE = "OCR ghi đè dữ liệu văn bản";

        public const string ACTION_PROMPT_TEMPLATE_SAVE_DRAFT = "Lưu nháp prompt OCR";
        public const string ACTION_PROMPT_TEMPLATE_PUBLISH = "Xuất bản prompt OCR";
        public const string ACTION_PROMPT_TEMPLATE_RESTORE = "Khôi phục prompt OCR thành nháp";
        public const string ACTION_PROMPT_TEMPLATE_DISCARD = "Bỏ nháp prompt OCR";

        public const string ACTION_SEED_ROLE ="Khởi tạo vai trò mặc định";
        public const string ACTION_SEED_PERMISSION = "Đồng bộ danh sách quyền";
        public const string ACTION_SEED_USER = "Khởi tạo tài khoản quản trị mặc định";
        public const string ACTION_SEED_ROLE_PERMISSION = "Khởi tạo quyền cho vai trò mặc định";
        public const string ACTION_SEED_PACKAGING = "Khởi tạo cấu hình đóng gói";

        public const string SOURCE_SYSTEM = "System";
    }
}
