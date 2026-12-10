namespace sh.be.shared.Constants.Core
{
    public static class NotificationConst
    {
        public const string TYPE_IMPORT_STARTED = "IMPORT_STARTED";
        public const string TYPE_IMPORT_DONE = "IMPORT_DONE";
        public const string TYPE_IMPORT_FAILED = "IMPORT_FAILED";
        public const string TYPE_EXPORT_DONE = "EXPORT_DONE";
        public const string TYPE_EXPORT_FAILED = "EXPORT_FAILED";
        public const string TYPE_QA_RETURNED = "QA_RETURNED";
        public const string TYPE_QA_RETURNED_DAILY = "QA_RETURNED_DAILY";
        public const string TYPE_PROJECT_DEADLINE = "PROJECT_DEADLINE";
        public const string TYPE_TICKET_ASSIGNED = "TICKET_ASSIGNED";
        public const string TYPE_TICKET_REVOKED = "TICKET_REVOKED";
        public const string TYPE_TICKET_TRANSFERRED = "TICKET_TRANSFERRED";
        public const string TYPE_ACCEPTANCE_STARTED = "ACCEPTANCE_STARTED";
        public const string TYPE_ACCEPTANCE_REOPENED = "ACCEPTANCE_REOPENED";
        public const string TYPE_ACCEPTANCE_DONE = "ACCEPTANCE_DONE";
        public const string TYPE_MEMBER_ADDED = "MEMBER_ADDED";
        public const string TYPE_MEMBER_REMOVED = "MEMBER_REMOVED";
        public const string TYPE_AI_OCR_DONE = "AI_OCR_DONE";
        public const string TYPE_AI_OCR_FAILED = "AI_OCR_FAILED";
        public const string TYPE_QA_SAMPLE_READY = "QA_SAMPLE_READY";
        public const string TYPE_QA_SAMPLE_CONCLUDED = "QA_SAMPLE_CONCLUDED";
        public const string TYPE_PACKAGE_VERIFY_DONE = "PACKAGE_VERIFY_DONE";
        public const string TYPE_PACKAGE_VERIFY_FAILED = "PACKAGE_VERIFY_FAILED";
        public const string TYPE_PACKAGE_BUILD_DONE = "PACKAGE_BUILD_DONE";
        public const string TYPE_PACKAGE_BUILD_FAILED = "PACKAGE_BUILD_FAILED";
        public const string TYPE_PROJECT_STORAGE_RELEASE_DONE = "PROJECT_STORAGE_RELEASE_DONE";
        public const string TYPE_PROJECT_STORAGE_RELEASE_FAILED = "PROJECT_STORAGE_RELEASE_FAILED";

        public const int TYPE_MAX_LENGTH = 50;
        public const int TITLE_MAX_LENGTH = 200;
        public const int BODY_MAX_LENGTH = 1000;

        // Tin cùng người + Type + cặp, dòng cũ chưa đọc tạo trong ngần này phút thì gom vào dòng đó
        public const int GROUP_WINDOW_MINUTES = 10;
        public static readonly string[] GROUPED_TYPES = [TYPE_QA_RETURNED, TYPE_TICKET_ASSIGNED, TYPE_TICKET_REVOKED, TYPE_TICKET_TRANSFERRED, TYPE_QA_SAMPLE_READY];
        // Payload giữ tối đa ngần này id văn bản mới nhất
        public const int PAYLOAD_MAX_SUBMISSIONS = 200;

        public const string QA_RETURNED_DAILY_RECURRING_JOB_ID = "notification-qa-returned-daily";
        // Thông báo giữ lại ngần này ngày (đã đọc hay chưa) rồi job dọn xoá
        public const int RETENTION_DAYS = 30;

        public const string PAIR_SEPARATOR = " · ";
        public const string SENTENCE_SEPARATOR = ". ";
        public const string TITLE_IMPORT_DONE_STAFF = "Đã cập nhật xong dữ liệu";
        public const string TITLE_IMPORT_DONE_MANAGER = "Import xong";
        public const string TITLE_ENTRY_REOPENED_STAFF = "Dự án đã mở lại nhập liệu";
        public const string TITLE_IMPORT_FAILED_MANAGER = "Import không thành công";
        public const string TITLE_EXPORT_DONE = "Xuất dữ liệu xong";
        public const string TITLE_EXPORT_FAILED = "Xuất dữ liệu không thành công";
        public const string TITLE_QA_RETURNED_FORMAT = "{0} văn bản bị QA trả lại";
        public const string TITLE_QA_RETURNED_DAILY = "QA trả lại trong ngày";
        public const string BODY_QA_RETURNED_DAILY_FORMAT = "{0} văn bản ở {1} dự án: {2}";
        public const string PROJECT_COUNT_FORMAT = "{0} ({1})";
        public const string LIST_SEPARATOR = ", ";
        public const string BODY_CONTINUE_ENTRY = "Bạn có thể nhập liệu tiếp.";
        public const string BODY_ACTOR_FORMAT = "Người chạy: {0}";
        public const string BODY_IMPORT_FAILED_FORMAT = "{0}. Dữ liệu chưa thay đổi";
        public const string BODY_EXPORT_DONE = "Mở màn Nhập / Xuất để lấy kết quả";
        public const string TITLE_AI_OCR_DONE = "OCR cả dự án xong";
        public const string TITLE_AI_OCR_FAILED = "OCR cả dự án không thành công";
        public const string BODY_AI_OCR_DONE = "Kết quả đã ghi vào dữ liệu văn bản";
        public const string TITLE_PACKAGE_VERIFY_DONE = "Kiểm phiên đóng gói xong";
        public const string TITLE_PACKAGE_VERIFY_FAILED = "Kiểm phiên đóng gói không thành công";
        public const string TITLE_PACKAGE_BUILD_DONE = "Dựng gói TT05 xong";
        public const string TITLE_PACKAGE_BUILD_FAILED = "Dựng gói TT05 không thành công";
        public const string BODY_PACKAGE_DONE = "Mở màn Kiểm tra & đóng gói để xem kết quả";
        public const string TITLE_PROJECT_STORAGE_RELEASE_DONE = "Giải phóng kho xong";
        public const string TITLE_PROJECT_STORAGE_RELEASE_FAILED = "Giải phóng kho không thành công";
        public const string BODY_PROJECT_STORAGE_RELEASE_DONE = "File gốc của văn bản đã ký đã xoá, dự án chuyển Lưu trữ";

        public const string TITLE_IMPORT_STARTED_STAFF = "Dự án đang cập nhật dữ liệu";
        public const string TITLE_IMPORT_STARTED_MANAGER = "Import đang chạy";
        public const string BODY_IMPORT_STARTED_STAFF = "Tạm dừng sửa văn bản cho tới khi xong.";

        public const string TITLE_DEADLINE_WARNING = "Dự án sắp hết hạn";
        public const string TITLE_DEADLINE_EXPIRED = "Dự án đã hết hạn";
        public const string TITLE_DEADLINE_ACCEPTING_OVERDUE = "Dự án đang nghiệm thu đã quá hạn";
        public const string BODY_DEADLINE_WARNING_FORMAT = "Còn {0} ngày, kết thúc {1:dd/MM/yyyy}";
        public const string BODY_DEADLINE_ENDED_FORMAT = "Đã kết thúc {0:dd/MM/yyyy}";

        public const string TITLE_TICKET_ASSIGNED_DATA_FORMAT = "{0} văn bản mới được giao nhập liệu";
        public const string TITLE_TICKET_ASSIGNED_QA_FORMAT = "{0} văn bản mới chờ bạn chấm";
        public const string TITLE_TICKET_ASSIGNED_QA_OWNERSHIP = "Bạn được giao phụ trách QA";
        public const string TITLE_TICKET_REVOKED_DATA_FORMAT = "{0} văn bản đã được rút khỏi phiếu của bạn";
        public const string TITLE_TICKET_REVOKED_QA_FORMAT = "{0} văn bản đã được rút khỏi phần bạn chấm";
        public const string TITLE_TICKET_TRANSFERRED_DATA_FORMAT = "{0} văn bản được chuyển cho bạn";
        public const string TITLE_TICKET_TRANSFERRED_QA_FORMAT = "{0} văn bản được chuyển sang phần bạn chấm";

        public const string TITLE_ACCEPTANCE_STARTED_MANAGER = "Dự án vào nghiệm thu";
        public const string TITLE_ACCEPTANCE_REOPENED_MANAGER = "Dự án được mở lại nghiệm thu";
        public const string TITLE_ACCEPTANCE_DONE = "Dự án đã hoàn tất nghiệm thu";
        public const string BODY_AUTOMATIC = "Tự động";
        public const string BODY_PERFORMER_FORMAT = "Người thực hiện: {0}";

        public const string TITLE_MEMBER_ADDED_LEADER = "Bạn được thêm làm Leader";
        public const string TITLE_MEMBER_ADDED_DATA = "Bạn được thêm vào dự án nhập liệu";
        public const string TITLE_MEMBER_ADDED_QA = "Bạn được thêm vào dự án chấm QA";
        public const string TITLE_MEMBER_REMOVED = "Bạn đã được gỡ khỏi dự án";

        public const string TITLE_QA_SAMPLE_READY = "Phiếu nhập liệu sẵn sàng bốc mẫu";
        public const string TITLE_QA_SAMPLE_NEXT_ROUND = "Phiếu đã rà lại, mẫu mới sẵn sàng";
        public const string BODY_QA_SAMPLE_READY_FORMAT = "Người nhập: {0}, {1} văn bản";
        public const string TITLE_QA_SAMPLE_PASSED = "Phiếu nhập liệu đạt QA";
        public const string TITLE_QA_SAMPLE_REJECTED = "Phiếu nhập liệu bị trả cả phiếu";
        public const string BODY_QA_SAMPLE_PASSED_FORMAT = "{0} văn bản đạt";
        public const string BODY_QA_SAMPLE_REJECTED_FORMAT = "{0}/{1} mẫu sai, rà lại {2} văn bản";
        public const string BODY_ENTRY_USER_FORMAT = "Người nhập: {0}";
    }
}
