namespace kho.be.shared.Constants.Core
{
    public static class BackgroundTaskConst
    {
        public const int STATUS_WAITING = 0;
        public const int STATUS_RUNNING = 1;
        public const int STATUS_RETRYING = 2;
        public const int STATUS_SUCCEEDED = 3;
        public const int STATUS_FAILED = 4;

        public const int KIND_MAX_LENGTH = 50;
        public const int REF_TYPE_MAX_LENGTH = 50;
        public const int REF_ID_MAX_LENGTH = 100;
        public const int EXCLUSIVE_KEY_MAX_LENGTH = 200;
        public const int ERROR_MESSAGE_MAX_LENGTH = 2000;

        // Kind kiểm thử, chỉ đăng ký khi chạy Development
        public const string KIND_DEV_DELAY = "DEV_DELAY";
        public const int DEV_DELAY_MAX_SECONDS = 600;

        public const string KIND_SIGNING_BATCH_ZIP = "SIGNING_BATCH_ZIP";
        public const string KIND_SYSTEM_SIGNING_PREPARE = "SYSTEM_SIGNING_PREPARE";
        public const string KIND_PACKAGE_VERIFY = "PACKAGE_VERIFY";
        public const string KIND_PACKAGE_BUILD = "PACKAGE_BUILD";
        public const string KIND_ARCHIVE_IMPORT = "ARCHIVE_IMPORT";
        public const string KIND_ARCHIVE_AIP_BUILD = "ARCHIVE_AIP_BUILD";
        public const string KIND_INTEGRITY_CHECK = "INTEGRITY_CHECK";
        public const string KIND_SUBMISSION_PACKAGE_CHECK = "SUBMISSION_PACKAGE_CHECK";
        public const string KIND_SUBMISSION_RETURN_ZIP = "SUBMISSION_RETURN_ZIP";
        public const string KIND_SUBMISSION_PROCESS_ZIP = "SUBMISSION_PROCESS_ZIP";
        public const string KIND_USAGE_COPY_ISSUE = "USAGE_COPY_ISSUE";
        public const string KIND_USAGE_DIP_BUILD = "USAGE_DIP_BUILD";
        public const string KIND_BACKUP_RUN = "BACKUP_RUN";
        public const string KIND_BACKUP_RESTORE = "BACKUP_RESTORE";
        public const string KIND_SIGNATURE_CHECK = "SIGNATURE_CHECK";
        public const string KIND_DISPOSAL_EXECUTE = "DISPOSAL_EXECUTE";
        public const string KIND_ARCHIVE_TIMESTAMP = "ARCHIVE_TIMESTAMP";
        public const string KIND_SEARCH_REBUILD = "SEARCH_REBUILD";
        public const string REF_TYPE_SIGNING_BATCH = "SIGNING_BATCH";
        public const string REF_TYPE_PACKAGE_SESSION = "PACKAGE_SESSION";

        public const string PACKAGE_SESSION_EXCLUSIVE_KEY_FORMAT = "PACKAGE_SESSION:{0}";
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

        public const string TITLE_DEV_DELAY = "Tác vụ kiểm thử";
        public const string TITLE_SIGNING_BATCH_ZIP = "Nén file đã ký";
        public const string TITLE_SYSTEM_SIGNING_PREPARE = "Chuẩn bị lô ký văn bản chưa ký";
        public const string TITLE_PACKAGE_VERIFY = "Kiểm phiên đóng gói";
        public const string TITLE_PACKAGE_BUILD = "Dựng gói TT05";
        public const string TITLE_ARCHIVE_IMPORT = "Nạp gói vào kho";
        public const string TITLE_ARCHIVE_AIP_BUILD = "Cập nhật gói AIP";
        public const string TITLE_INTEGRITY_CHECK = "Kiểm tra tài liệu lưu trữ số";
        public const string TITLE_SUBMISSION_PACKAGE_CHECK = "Kiểm gói thu nộp";
        public const string TITLE_SUBMISSION_RETURN_ZIP = "Nén hồ sơ không đạt";
        public const string TITLE_SUBMISSION_PROCESS_ZIP = "Nén hồ sơ quá trình thu nộp";
        public const string TITLE_BACKUP_RUN = "Sao lưu dữ liệu";
        public const string TITLE_BACKUP_RESTORE = "Phục hồi tệp từ bản sao lưu";
        public const string TITLE_SIGNATURE_CHECK = "Kiểm chữ ký số";
        public const string TITLE_ARCHIVE_TIMESTAMP = "Gia hạn dấu thời gian lưu trữ";
        public const string TITLE_DISPOSAL_EXECUTE = "Thực hiện huỷ tài liệu";
        public const string TITLE_SEARCH_REBUILD = "Dựng lại chỉ mục tìm kiếm";

        public const string FAILED_MESSAGE = "Tác vụ lỗi do sự cố hệ thống, vui lòng chạy lại";
        public const string INTERRUPTED_MESSAGE = "Tác vụ bị gián đoạn, vui lòng chạy lại";
        public const string RUNNING_MESSAGE_FORMAT = "Đối tượng đang có tác vụ chạy (tác vụ #{0})";
    }
}
