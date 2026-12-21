namespace kho.be.shared.Constants.Disposal
{
    // Danh mục tài liệu lưu trữ số hết giá trị (TT05 Đ48)
    public static class DisposalConst
    {
        public const int REASON_DUPLICATE = 1;
        public const int REASON_EXPIRED = 2;
        public static readonly IReadOnlyDictionary<int, string> REASON_NAMES = new Dictionary<int, string>
        {
            [REASON_DUPLICATE] = "Trùng lặp",
            [REASON_EXPIRED] = "Hết thời hạn lưu trữ",
        };

        // Đã huỷ dành cho bước huỷ thật (quyết định huỷ — TT05 Đ50); Giữ lại: không huỷ, không đổi thời hạn (NĐ 113 Đ20.3)
        public const int STATUS_REVIEW = 1;
        public const int STATUS_EXTENDED = 2;
        public const int STATUS_DESTROYED = 3;
        public const int STATUS_RETAINED = 4;
        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_REVIEW] = "Xem xét hủy",
            [STATUS_EXTENDED] = "Đã gia hạn",
            [STATUS_DESTROYED] = "Đã huỷ",
            [STATUS_RETAINED] = "Giữ lại",
        };

        public const string LEVEL_DOSSIER = "dossier";
        public const string LEVEL_DOCUMENT = "document";

        public const int REASON_TEXT_MAX_LENGTH = 500;
        public const int NOTE_MAX_LENGTH = 1000;
        public const int HANDLE_NOTE_MAX_LENGTH = 1000;
        public const int EXPORT_TEXT_MAX_LENGTH = 100;

        public const string DUPLICATE_REASON_FORMAT = "Trùng lặp với hồ sơ {0} tiếp nhận ngày {1:dd/MM/yyyy}";
        public const string DUPLICATE_REASON_UNKNOWN_FORMAT = "Trùng lặp với hồ sơ {0}";
        public const string EXPIRED_REASON_FORMAT = "Hết thời hạn lưu trữ {0} (hết năm {1})";
        // Ghi chú tài liệu giấy (TT05 Đ48.5) điền sẵn khi hồ sơ có mã hồ sơ giấy
        public const string PAPER_NOTE_FORMAT = "Có tài liệu giấy: {0}";
        public const string EXTEND_EDIT_REASON_FORMAT = "Gia hạn (đánh giá lại): {0}";
        // Giữ lại chỉ hiệu lực cho danh mục năm đó: dòng đưa lại ở năm sau nhắc lần giữ lại gần nhất
        public const string RETAIN_REASON_FORMAT = "Giữ lại: {0}";
        public const string RETAINED_BEFORE_FORMAT = "{0}. Đã giữ lại năm {1}: {2}";
        public const string EVENT_EXPIRED_FORMAT = "Đưa vào danh mục tài liệu hết giá trị năm {0}: {1}";
        public const string NOTE_TOO_LONG_FORMAT = "Ghi chú tối đa {0} ký tự";
        public const string EXPORT_TEXT_TOO_LONG_FORMAT = "Số, ký hiệu và địa danh tối đa {0} ký tự";

        public const string AUDIT_SCAN_FORMAT = "Quét danh mục hết giá trị năm {0}: {1} hồ sơ hết hạn, {2} tài liệu hết hạn, {3} hồ sơ trùng lặp bù dòng";
        public const string AUDIT_RETAIN_FORMAT = "Giữ lại trong danh mục hết giá trị: {0}";
        public const string AUDIT_NOTE_FORMAT = "Sửa ghi chú danh mục hết giá trị: {0}";

        public const string IN_PROPOSAL_FORMAT = "Dòng đang nằm trong đề nghị huỷ {0} chưa xong, gỡ khỏi đề nghị trước";

        // Cảnh báo tài liệu dự kiến huỷ đang gắn hồ sơ chưa hết hạn (NĐ 113 Đ20.3), không chặn huỷ
        public const int WARNING_DOSSIER_NOT_EXPIRED = 1;
        public const int WARNING_ORIGINAL_FILE = 2;
        public const string WARNING_DOSSIER_NOT_EXPIRED_FORMAT = "Hồ sơ {0} chứa tài liệu còn Đang lưu và chưa hết hạn";
        public const string WARNING_ORIGINAL_FILE_FORMAT = "Là bản gốc của tệp dùng chung với hồ sơ Đang lưu: {0}";
        public const int WARNING_DOSSIER_LIMIT = 5;
        public const string WARNING_MORE_FORMAT = "{0} và {1} hồ sơ khác";
        public const string WARNING_SEPARATOR = ", ";

        public const string NOTIFY_REF_TYPE = "DisposalList";
        public const string NOTIFY_BODY_FORMAT = "Đã đưa {0} hồ sơ, {1} tài liệu vào danh mục năm {2}";

        public const string EXPORT_FILE_NAME_FORMAT = "DanhMucHetGiaTri_{0}.docx";
        public const string EXPORT_FONDS_SEPARATOR = "; ";
        public const string TITLE_SEPARATOR = " ";

        public const string SCAN_RECURRING_JOB_ID = "disposal-scan";
    }
}
