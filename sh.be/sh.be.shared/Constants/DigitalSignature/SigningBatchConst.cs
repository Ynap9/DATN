namespace sh.be.shared.Constants.DigitalSignature
{
    public static class SigningBatchConst
    {
        public const int NEW = 0;
        public const int SIGNING = 1;
        public const int DONE = 2;
        public const int CANCELLED = 3;
        public const int FAILED = 4;
        public const int PAUSED = 5;

        public static readonly IReadOnlyList<int> STATUSES = [NEW, SIGNING, DONE, CANCELLED, FAILED, PAUSED];
        public static readonly IReadOnlyList<int> RUNNING_STATUSES = [SIGNING, PAUSED];
        public static readonly IReadOnlyList<int> SESSION_OPENABLE_STATUSES = [NEW, PAUSED, FAILED];
        public static readonly IReadOnlyList<int> SESSION_CAPABLE_STATUSES = [NEW, SIGNING, PAUSED, FAILED];
        public static readonly IReadOnlyList<int> UNFINISHED_STATUSES = [NEW, SIGNING, PAUSED, FAILED];
        public static readonly IReadOnlyList<int> FINISHED_STATUSES = [DONE, CANCELLED];
        public static readonly IReadOnlyList<int> DELETABLE_STATUSES = [NEW, DONE, CANCELLED, FAILED];

        public const int MAX_FILES_PER_UPLOAD = 200;
        public const long MAX_UPLOAD_BYTES = 512L * 1024 * 1024;
        public const long BYTES_PER_MEGABYTE = 1024L * 1024;
        public const int DEFAULT_MAX_FILE_MEGABYTES = 150;
        public const int DEFAULT_INFLIGHT_MEGABYTES = 512;
        public const int UPLOAD_PARALLELISM = 4;

        public const string PDF_EXTENSION = ".pdf";
        public const string PDF_CONTENT_TYPE = "application/pdf";
        public const string OBJECT_KEY_PREFIX = "digital-signature/signing-batch";
        public const string SOURCE_FOLDER = "source";
        public const string SIGNED_FOLDER = "signed";
        public const int SIGNED_URL_MINUTES = 15;
        public const int ABANDONED_DAYS = 7;
        public const string CLEANUP_RECURRING_JOB_ID = "signing-batch-cleanup";
        public const string ZIP_JOB_TYPE = "signing-batch-zip";
        public const string ZIP_FOLDER = "zip";
        public const string ZIP_EXTENSION = ".zip";
        public const string ZIP_CONTENT_TYPE = "application/zip";
        // Số file đã ký tải trước cùng lúc khi nén ZIP: mỗi lượt tải chờ kho phản hồi là chính nên tải tuần tự rất chậm
        public const int ZIP_PARALLEL_DOWNLOADS = 6;
        public const int ZIP_URL_MINUTES = 15;
        public const string ZIP_FAILED_MESSAGE = "Không nén được các file đã ký, vui lòng thử lại";

        public const int MAX_RUNNING_BATCHES = 3;
        public const int PREPARE_WORKERS = 4;
        public const int TSA_CONNECTIONS = 4;
        public const int FINISH_SLOTS = 4;
        public const int TSA_FAILURES_TO_PAUSE = 5;
        public const int REQUEST_BATCH_SIZE = 8;
        public const int PREFETCH_FILES = 16;
        public const int PREPARE_BYTES_FACTOR = 5;
        public const int LONG_POLL_SECONDS = 25;
        public const int SIGNATURE_TIMEOUT_SECONDS = 120;

        public const string FAILED_FILES_REASON = "Còn file ký lỗi. Mở phiên rồi ký tiếp để ký lại các file lỗi";
        public const string SKIP_REASON_EMPTY = "File rỗng";
        public const string SKIP_REASON_NOT_PDF = "Không phải file PDF";
        public const string SKIP_REASON_TOO_LARGE = "File lớn hơn {0} MB";
        public const string SKIP_REASON_DUPLICATE = "Trùng tên với file đã có trong lô";
        public const string PROJECT_FILE_NAME_FORMAT = "{0}_{1}";
        public const int SOURCE_READ_CHUNK_BYTES = 81920;
        public const string PAUSED_BY_USER_REASON = "Người dùng tạm dừng";
        public const string PAUSED_BY_TSA_REASON = "TSA lỗi liên tiếp nên lô tạm dừng. Thử ký tiếp sau ít phút";
        public const string PAUSED_BY_SESSION_REASON = "Phiên ký đã đóng (plugin tắt, rút token hoặc đóng tab)";
        public const string PAUSED_BY_SIGNATURE_TIMEOUT_REASON = "Quá thời gian chờ chữ ký từ máy người ký (mất kết nối trình duyệt hoặc plugin). Bấm ký tiếp để ký các file còn lại";
        public const string PAUSED_BY_RESTART_REASON = "Máy chủ khởi động lại khi lô đang ký";
        public const string FAILED_BY_SYSTEM_REASON = "Lỗi hệ thống khi ký lô";
        public const int MAX_ERROR_MESSAGE_LENGTH = 1000;
    }
}
