using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Core;

namespace kho.be.shared.Constants.DigitalSignature
{
    // Ký số văn bản trên kho: lô ký thường của người ký, mỗi file nối với đối tượng nghiệp vụ nhận bản đã ký
    public static class SystemSigningConst
    {
        public const string REF_TYPE_ARCHIVE_DOCUMENT = "ArchiveDocument";
        // Văn bản hệ thống sinh của lô 2: biên bản / quyết định thu nộp, bản sao có xác thực và DIP, kết quả cung cấp thông tin
        public const string REF_TYPE_SUBMISSION_MINUTES = "SubmissionMinutes";
        public const string REF_TYPE_USAGE_COPY = "UsageCopy";
        public const string REF_TYPE_USAGE_INFO_RESULT = "UsageInfoResult";
        public const int REF_TYPE_MAX_LENGTH = 50;
        public const int APPLY_ERROR_MAX_LENGTH = 1000;

        // Lô chưa xong vẫn giữ văn bản: Lỗi còn file ký lại được nên cũng tính là chưa xong
        public static readonly IReadOnlyList<int> UNFINISHED_BATCH_STATUSES =
            [SigningBatchConst.NEW, SigningBatchConst.SIGNING, SigningBatchConst.PAUSED, SigningBatchConst.FAILED];

        // Văn bản của hồ sơ đang trong kho (Đang lưu, Chờ duyệt thu nộp) mới đưa vào lô ký
        public static readonly IReadOnlyList<int> SIGNABLE_DOSSIER_STATUSES = [ArchiveConst.STATUS_ACTIVE, ArchiveConst.STATUS_PENDING_APPROVAL];

        public static readonly IReadOnlyList<int> PREPARE_UNFINISHED_TASK_STATUSES =
            [BackgroundTaskConst.STATUS_WAITING, BackgroundTaskConst.STATUS_RUNNING, BackgroundTaskConst.STATUS_RETRYING];

        public const string PREPARE_EXCLUSIVE_KEY_FORMAT = "SYSTEM_SIGNING_ACCESSION_{0}";
        public const string ACCESSION_FOLDER_NAME_FORMAT = "Lần nạp {0}";
        // Bản đã ký thành bản hiện hành, đặt cạnh tệp gốc kèm số phiên bản để tệp cũ vẫn còn nguyên
        public const string VERSION_FILE_SUFFIX_FORMAT = "_v{0}.pdf";
        public const string EVENT_SIGNED_FORMAT = "Ký số tệp ({0}), lô ký {1}";

        public const int VERSION_REASON_SIGN = 1;
        public const int VERSION_REASON_RESIGN = 2;
        public const int VERSION_REASON_ARCHIVE_TIMESTAMP = 3;

        public const string PREPARE_PROGRESS_FORMAT = "Đã kiểm {0} / {1} văn bản, {2} văn bản chưa ký, {3} tệp không đọc được";
        public const string NO_UNSIGNED_MESSAGE = "Mọi văn bản của lần nạp đã có chữ ký số, không cần ký";
        public const string NO_READABLE_UNSIGNED_FORMAT = "Không có tệp chưa ký nào đọc được; {0} tệp không đọc được, xem ở Kiểm tra toàn vẹn";
    }
}
