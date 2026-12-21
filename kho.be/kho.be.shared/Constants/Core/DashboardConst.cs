using kho.be.shared.Constants.Auth;

namespace kho.be.shared.Constants.Core
{
    // Trang chủ số liệu và báo cáo thống kê theo kỳ (NĐ 113 Đ21.1, TT05 Đ44.3b)
    public static class DashboardConst
    {
        // Kỳ mặc định 30 ngày tính cả hôm nay
        public const int DEFAULT_PERIOD_DAYS = 30;
        public const int EXPORT_MAX_YEARS = 1;

        public const int ATTENTION_REGISTRATION_OVERDUE = 1;
        public const int ATTENTION_APPROVAL_OVERDUE = 2;
        public const int ATTENTION_REQUEST_OVERDUE = 3;
        public const int ATTENTION_BACKUP_NOT_PASSED = 4;
        public const int ATTENTION_INTEGRITY_PENDING = 5;
        public const int ATTENTION_SIGNATURE_REVOKED = 6;
        public const int ATTENTION_SIGNATURE_EXPIRING = 7;
        public const int ATTENTION_PROCESSING_OVERDUE = 8;
        public const int ATTENTION_SIGNATURE_INVALID = 9;
        public const int ATTENTION_SIGNATURE_EXPIRED = 10;

        public static readonly IReadOnlyDictionary<int, string> ATTENTION_NAMES = new Dictionary<int, string>
        {
            [ATTENTION_REGISTRATION_OVERDUE] = "Đăng ký nộp quá hạn trả lời",
            [ATTENTION_APPROVAL_OVERDUE] = "Đăng ký nộp đã trình quá hạn phê duyệt",
            [ATTENTION_PROCESSING_OVERDUE] = "Đăng ký nộp đang xử lý quá hạn phê duyệt",
            [ATTENTION_REQUEST_OVERDUE] = "Phiếu yêu cầu quá hạn",
            [ATTENTION_BACKUP_NOT_PASSED] = "Lượt sao lưu gần nhất không đạt",
            [ATTENTION_INTEGRITY_PENDING] = "Lượt kiểm toàn vẹn có lỗi chưa khắc phục",
            [ATTENTION_SIGNATURE_REVOKED] = "Chữ ký bị thu hồi",
            [ATTENTION_SIGNATURE_INVALID] = "Chữ ký không hợp lệ",
            [ATTENTION_SIGNATURE_EXPIRED] = "Chữ ký hết hạn bảo vệ",
            [ATTENTION_SIGNATURE_EXPIRING] = "Chữ ký sắp hết hạn bảo vệ",
        };

        // Quyền mở màn đích của từng khối (như [Permission] của API danh sách màn đó); người xem không có thì không thấy khối
        public static readonly IReadOnlyDictionary<int, string[]> ATTENTION_PERMISSIONS = new Dictionary<int, string[]>
        {
            [ATTENTION_REGISTRATION_OVERDUE] = [PermissionConstants.FUNCTION_REGISTRATION_VIEW],
            [ATTENTION_APPROVAL_OVERDUE] = [PermissionConstants.FUNCTION_SUBMISSION_APPROVE],
            [ATTENTION_PROCESSING_OVERDUE] = [PermissionConstants.FUNCTION_SUBMISSION_RECEIVE],
            [ATTENTION_REQUEST_OVERDUE] = [PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW, PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE],
            [ATTENTION_BACKUP_NOT_PASSED] = [PermissionConstants.FUNCTION_BACKUP_VIEW],
            [ATTENTION_INTEGRITY_PENDING] = [PermissionConstants.FUNCTION_INTEGRITY_VIEW],
            [ATTENTION_SIGNATURE_REVOKED] = [PermissionConstants.FUNCTION_SIGNATURE_CHECK_VIEW],
            [ATTENTION_SIGNATURE_INVALID] = [PermissionConstants.FUNCTION_SIGNATURE_CHECK_VIEW],
            [ATTENTION_SIGNATURE_EXPIRED] = [PermissionConstants.FUNCTION_SIGNATURE_CHECK_VIEW],
            [ATTENTION_SIGNATURE_EXPIRING] = [PermissionConstants.FUNCTION_SIGNATURE_CHECK_VIEW],
        };

        public const string DATE_FORMAT = "dd/MM/yyyy";
        public const string DATE_TIME_FORMAT = "dd/MM/yyyy HH:mm";
        public const string EXPORT_FILE_NAME_FORMAT = "ThongKeKho_{0:yyyyMMdd}_{1:yyyyMMdd}.xlsx";
        public const string PERIOD_FORMAT = "Kỳ thống kê: {0} – {1}";
        public const string PERCENT_FORMAT = "{0:0.#}%";
        public const string EMPTY_TEXT = "—";
        public const double BYTES_PER_MB = 1024d * 1024d;
        public const string TOTAL_NAME = "Tổng cộng";
        public const string COLUMN_CONTENT = "Nội dung";
        public const string COLUMN_COUNT = "Số lượng";
        public const string COLUMN_STATUS = "Trạng thái";
        public const string COLUMN_TOTAL = "Tổng";

        public const string SHEET_ARCHIVE = "Tài liệu";
        public const string ARCHIVE_TITLE_FORMAT = "Tài liệu đang lưu theo phông tại thời điểm xuất {0}; cột cuối tính trong kỳ {1} – {2}";
        public static readonly IReadOnlyList<string> ARCHIVE_HEADERS =
            ["Mã phông", "Tên phông", "Hồ sơ", "Gói tài liệu", "Văn bản", "Trang", "Dung lượng (MB)", "Tiếp nhận trong kỳ (hồ sơ, gói tài liệu)"];

        public const string SHEET_SUBMISSION = "Thu nộp";
        public const string ROW_REGISTRATION_RECEIVED = "Đăng ký nộp gửi trong kỳ";
        public const string ROW_REGISTRATION_COMPLETED = "Đăng ký nộp hoàn thành trong kỳ";
        public const string ROW_DOSSIER_RECEIVED = "Hồ sơ tiếp nhận vào kho";
        public const string ROW_PACKAGE_RECEIVED = "Gói tài liệu tiếp nhận vào kho";
        public const string TITLE_REGISTRATION_STATUS = "Trạng thái hiện tại của đăng ký nộp gửi trong kỳ";
        public const string TITLE_REGISTRATION_ON_TIME = "Trả lời đăng ký nộp đúng hạn (đăng ký gửi trong kỳ, tính theo lần trả lời đầu tiên)";
        public static readonly IReadOnlyList<string> ON_TIME_HEADERS = ["Đúng hạn", "Tổng đã trả lời hoặc quá hạn", "Tỷ lệ"];

        public const string SHEET_USAGE = "Khai thác";
        public const string TITLE_REQUEST = "Phiếu yêu cầu nhận trong kỳ theo loại và kết quả";
        public const string COLUMN_REQUEST_KIND = "Loại phiếu";
        public const string TITLE_REQUEST_ON_TIME = "Trả kết quả phiếu yêu cầu đúng hạn (phiếu nhận trong kỳ, không tính phiếu độc giả huỷ)";
        public const string TITLE_READER = "Độc giả theo đối tượng";
        public static readonly IReadOnlyList<string> READER_HEADERS = ["Quốc tịch", "Tổ chức", "Độc giả mới trong kỳ", "Tổng độc giả tại thời điểm xuất"];

        public const string SHEET_PRESERVATION = "Bảo quản";
        public const string TITLE_BACKUP = "Sao lưu theo loại và kết quả";
        public const string COLUMN_BACKUP_KIND = "Loại sao lưu";
        public const string TITLE_INTEGRITY = "Kiểm toàn vẹn";
        public static readonly IReadOnlyList<string> INTEGRITY_HEADERS =
            ["Lượt kiểm", "Lượt có lỗi", "Lượt hồ sơ đã kiểm", "Lỗi tìm thấy", "Lỗi chưa khắc phục"];
        public const string TITLE_SIGNATURE_FORMAT = "Kiểm chữ ký số: {0} lượt trong kỳ; số liệu của lượt hoàn thành gần nhất trong kỳ ({1})";
        public const string TITLE_INCIDENT = "Sự cố theo nguyên nhân và tình trạng";
        public const string COLUMN_INCIDENT_CAUSE = "Nguyên nhân";

        public const string SHEET_DISPOSAL = "Huỷ";
        public const string TITLE_DISPOSAL_PROPOSAL = "Trạng thái hiện tại của đề nghị huỷ lập trong kỳ";
        public const string TITLE_DISPOSAL_EXECUTED = "Đã huỷ trong kỳ theo lý do";
        public static readonly IReadOnlyList<string> DISPOSAL_EXECUTED_HEADERS = ["Lý do", "Hồ sơ", "Tài liệu riêng lẻ"];
    }
}
