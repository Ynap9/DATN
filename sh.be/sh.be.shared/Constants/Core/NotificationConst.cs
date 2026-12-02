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

        public const int TYPE_MAX_LENGTH = 50;
        public const int TITLE_MAX_LENGTH = 200;
        public const int BODY_MAX_LENGTH = 1000;

        // Tin cùng người + Type + cặp, dòng cũ chưa đọc tạo trong ngần này phút thì gom vào dòng đó
        public const int GROUP_WINDOW_MINUTES = 10;
        public static readonly string[] GROUPED_TYPES = [TYPE_QA_RETURNED, TYPE_TICKET_ASSIGNED, TYPE_TICKET_REVOKED, TYPE_TICKET_TRANSFERRED];
        // Payload giữ tối đa ngần này id văn bản mới nhất
        public const int PAYLOAD_MAX_SUBMISSIONS = 200;

        public const string QA_RETURNED_DAILY_RECURRING_JOB_ID = "notification-qa-returned-daily";
        // Thông báo giữ lại ngần này ngày (đã đọc hay chưa) rồi job dọn xoá
        public const int RETENTION_DAYS = 30;

        public const string PAIR_SEPARATOR = " · ";
        public const string SENTENCE_SEPARATOR = ". ";
        public const string TITLE_IMPORT_DONE_STAFF = "Đã cập nhật xong dữ liệu";
        public const string TITLE_IMPORT_DONE_MANAGER = "Import xong";
        public const string TITLE_IMPORT_FAILED_STAFF = "Dự án đã mở lại nhập liệu";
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
    }
}
