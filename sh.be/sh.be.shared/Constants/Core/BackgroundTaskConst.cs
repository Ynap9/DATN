namespace sh.be.shared.Constants.Core
{
    public static class BackgroundTaskConst
    {
        public const int STATUS_WAITING = 0;
        public const int STATUS_RUNNING = 1;
        public const int STATUS_RETRYING = 2;
        public const int STATUS_SUCCEEDED = 3;
        public const int STATUS_FAILED = 4;

        // Import văn bản từ Google Sheet / Excel, mỗi cặp dự án · loại văn bản một import
        public const string KIND_SUBMISSION_IMPORT = "SUBMISSION_IMPORT";
        // Xuất văn bản ra file Excel tải về / ra tab Google Sheet
        public const string KIND_SUBMISSION_EXPORT_EXCEL = "SUBMISSION_EXPORT_EXCEL";
        public const string KIND_SUBMISSION_EXPORT_SHEET = "SUBMISSION_EXPORT_SHEET";
        // OCR mọi văn bản của một dự án, ghi kết quả vào dữ liệu văn bản
        public const string KIND_AI_OCR_PROJECT = "AI_OCR_PROJECT";
        // Kiểm phiên đóng gói / dựng gói TT05 của một phiên; mỗi phiên chỉ một tác vụ chạy, khoá theo phiên
        public const string KIND_PACKAGE_VERIFY = "PACKAGE_VERIFY";
        public const string KIND_PACKAGE_BUILD = "PACKAGE_BUILD";
        public const string PACKAGE_SESSION_EXCLUSIVE_KEY_FORMAT = "PACKAGE_SESSION:{0}";
        // Giải phóng kho một dự án Đã xong, khoá theo dự án
        public const string KIND_PROJECT_STORAGE_RELEASE = "PROJECT_STORAGE_RELEASE";

        // Kind kiểm thử, chỉ đăng ký khi chạy Development
        public const string KIND_DEV_DELAY = "DEV_DELAY";
        public const int DEV_DELAY_MAX_SECONDS = 600;
        public const string DEV_DELAY_FAIL_MESSAGE = "Giả lỗi tạm thời lần {0}";
        public const string DEV_DELAY_PROGRESS_FORMAT = "Đã chạy {0}/{1} giây";

        // Số lần thử lại lỗi tạm thời, mỗi lần chờ theo mốc tương ứng
        public const int MAX_ATTEMPTS = 3;
        public static readonly int[] RETRY_DELAY_SECONDS = [30, 120, 300];

        // Tiến độ ghi DB tối đa 1 lần trong khoảng này, lần báo dày hơn gộp vào lần ghi sau
        public const int PROGRESS_SAVE_INTERVAL_MILLISECONDS = 1000;
        public const int PROGRESS_TEXT_MAX_LENGTH = 500;
        public const int PROGRESS_DONE = 100;

        public const string WATCHDOG_RECURRING_JOB_ID = "background-task-watchdog";
        public const string CLEANUP_RECURRING_JOB_ID = "background-task-cleanup";
        // Đang chạy mà mất nhịp sống quá ngần này phút thì coi là gián đoạn
        public const int HEARTBEAT_TIMEOUT_MINUTES = 10;
        // Chờ quá ngần này phút mà không có server nghe queue thì chốt Lỗi
        public const int WAITING_TIMEOUT_MINUTES = 30;
        // Tác vụ đã xong / lỗi giữ lại ngần này ngày rồi xoá
        public const int RETENTION_DAYS = 30;

        // Tên tác vụ cho người đọc
        public const string TITLE_IMPORT_FORMAT = "Import {0} · {1}";
        public const string TITLE_IMPORT_SOURCE_GOOGLE = "Google";
        public const string TITLE_IMPORT_SOURCE_EXCEL = "Excel";
        public const string TITLE_IMPORT_MODE_APPEND = "Thêm mới";
        public const string TITLE_IMPORT_MODE_BLANK = "Bổ sung";
        public const string TITLE_IMPORT_MODE_OVERWRITE = "Ghi đè";
        public const string TITLE_EXPORT_EXCEL = "Xuất Excel";
        public const string TITLE_EXPORT_SHEET = "Xuất Google Sheet";
        public const string TITLE_DEV_DELAY = "Tác vụ kiểm thử";
        public const string TITLE_AI_OCR_PROJECT_FORMAT = "OCR cả dự án · {0}";
        public const string TITLE_AI_OCR_MODE_OVERWRITE = "Ghi đè tất cả";
        public const string TITLE_AI_OCR_MODE_SKIP = "Bỏ qua văn bản đã sửa";
        public const string TITLE_PACKAGE_VERIFY_FORMAT = "Kiểm phiên đóng gói #{0}";
        public const string TITLE_PACKAGE_BUILD_FORMAT = "Dựng gói TT05 · phiên #{0}";
        public const string TITLE_PROJECT_STORAGE_RELEASE = "Giải phóng kho dự án";

        public const string FAILED_MESSAGE = "Tác vụ lỗi do sự cố hệ thống, vui lòng chạy lại";
        public const string INTERRUPTED_MESSAGE = "Tác vụ bị gián đoạn, vui lòng chạy lại";
        public const string RUNNING_MESSAGE_FORMAT = "Cặp đang có tác vụ chạy (tác vụ #{0})";
    }
}
