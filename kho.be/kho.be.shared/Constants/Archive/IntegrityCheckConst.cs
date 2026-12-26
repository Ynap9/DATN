namespace kho.be.shared.Constants.Archive
{
    // Kiểm tra tài liệu lưu trữ số theo TT05 Đ29: kế hoạch năm theo phông, đợt kiểm tính lại SHA-256 và kiểm dữ liệu chủ
    public static class IntegrityCheckConst
    {
        public const int STATUS_RUNNING = 1;
        public const int STATUS_DONE = 2;
        public const int STATUS_FAILED = 3;

        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_RUNNING] = "Đang kiểm",
            [STATUS_DONE] = "Hoàn thành",
            [STATUS_FAILED] = "Lỗi",
        };

        public const int KIND_MISSING_FILE = 1;
        public const int KIND_HASH_MISMATCH = 2;
        public const int KIND_MISSING_AIP = 3;
        public const int KIND_METADATA = 4;

        public static readonly IReadOnlyDictionary<int, string> KIND_NAMES = new Dictionary<int, string>
        {
            [KIND_MISSING_FILE] = "Mất tệp",
            [KIND_HASH_MISMATCH] = "Sai mã băm",
            [KIND_MISSING_AIP] = "Thiếu gói AIP",
            [KIND_METADATA] = "Dữ liệu chủ",
        };

        public const int FIX_PENDING = 1;
        public const int FIX_DONE = 2;

        public static readonly IReadOnlyDictionary<int, string> FIX_STATUS_NAMES = new Dictionary<int, string>
        {
            [FIX_PENDING] = "Chưa xử lý",
            [FIX_DONE] = "Đã khắc phục",
        };

        // Hồ sơ Chờ xử lý trùng, Không tiếp nhận chưa / không thuộc kho nên không kiểm
        public static readonly IReadOnlyList<int> CHECKED_DOSSIER_STATUSES = [ArchiveConst.STATUS_ACTIVE, ArchiveConst.STATUS_DISPOSAL_REVIEW];

        // Trong 3 năm phải kiểm toàn bộ tài liệu (Đ29.2): phông chưa kiểm hoặc lần gần nhất cách năm nay từ ngần này năm thì cảnh báo
        public const int FULL_CHECK_YEARS = 3;

        public const int FONDS_IDS_MAX_LENGTH = 4000;
        public const int NOTE_MAX_LENGTH = 2000;
        public const int DEVICE_MAX_LENGTH = 500;
        public const int PROPOSAL_MAX_LENGTH = 4000;
        public const int MESSAGE_MAX_LENGTH = 2000;
        public const int FIX_NOTE_MAX_LENGTH = 2000;
        public const char FONDS_IDS_SEPARATOR = ',';

        public const string REF_TYPE_RUN = "IntegrityCheckRun";
        public const string EXCLUSIVE_KEY_FORMAT = "INTEGRITY_CHECK_{0}";

        public const string MISSING_FILE_MESSAGE = "Không tìm thấy tệp tại địa chỉ lưu trữ";
        public const string HASH_MISMATCH_FORMAT = "Mã băm SHA-256 tính lại {0} khác mã băm đã lưu {1}";
        public const string AIP_NOT_BUILT_MESSAGE = "Hồ sơ chưa có gói AIP";
        public const string SEAL_BROKEN_FORMAT = "Niêm phong không còn nguyên: {0}";
        public const string SEAL_ERROR_SEPARATOR = ", ";
        public const string MISSING_AIP_MESSAGE = "Không tìm thấy gói AIP tại địa chỉ lưu trữ";
        public const string TOTAL_DOC_MISMATCH_FORMAT = "Số văn bản thực tế {0} ≠ tổng số văn bản {1}";
        public const string NUMBER_OF_PAGE_MISMATCH_FORMAT = "Tổng số trang văn bản {0} ≠ số lượng trang hồ sơ {1}";
        public const string MESSAGE_SEPARATOR = "; ";
        public const string RUN_NAME_FORMAT = "phông {0} năm {1}";
        public const string EVENT_DETAIL_FORMAT = "Kiểm tra tài liệu {0}: {1}";
        public const string EVENT_AIP_DETAIL_FORMAT = "Kiểm tra tài liệu {0}, gói AIP: {1}";
        public const string EVENT_PASSED_MESSAGE = "đạt";
        public const string PROGRESS_FORMAT = "Đã kiểm {0}/{1} hồ sơ";
        public const string NOTIFICATION_BODY_FORMAT = "Đợt kiểm tra tài liệu {0} có {1} lỗi";

        public const string AUDIT_PLAN_CREATE_FORMAT = "Lập kế hoạch kiểm tra năm {0}";
        public const string AUDIT_PLAN_UPDATE_FORMAT = "Sửa kế hoạch kiểm tra năm {0}";
        public const string AUDIT_RUN_START_FORMAT = "Bắt đầu kiểm tra tài liệu {0}";
        public const string AUDIT_ERROR_FIX_FORMAT = "Đánh dấu đã khắc phục lỗi {0} của hồ sơ {1}";
        public const string AUDIT_PROPOSAL_FORMAT = "Ghi đề xuất khắc phục đợt kiểm {0}";

        // Biên bản PL7_01 (Đ29.4e)
        public const string REPORT_TIME_FORMAT = "Từ {0} đến {1}";
        public const string REPORT_DATE_TIME_FORMAT = "HH:mm 'ngày' dd/MM/yyyy";
        public const string REPORT_CONTENT_FORMAT = "Phông {0} - {1}: a) tính lại mã băm SHA-256 toàn bộ tệp văn bản và so với mã băm đã lưu; "
            + "b) kiểm gói AIP còn tại địa chỉ lưu trữ, mã băm và niêm phong của gói; c) kiểm khả năng tiếp cận và tính chính xác của dữ liệu chủ (trường bắt buộc, "
            + "số văn bản, số trang) với tệp kèm theo";
        public const string REPORT_NORMAL_FORMAT = "{0} tệp văn bản của {1} hồ sơ";
        public const string REPORT_FILE_FORMAT = "{0} ({1})";
        public const string REPORT_DOSSIER_FORMAT = "Hồ sơ {0}";
        public const string REPORT_CHECKED = "x";
        public const string REPORT_FILE_NAME_FORMAT = "BienBanKiemTra_{0}.pdf";
    }
}
