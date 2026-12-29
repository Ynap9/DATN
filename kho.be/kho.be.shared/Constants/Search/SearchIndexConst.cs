using kho.be.shared.Constants.Archive;

namespace kho.be.shared.Constants.Search
{
    public static class SearchIndexConst
    {
        public const string RECURRING_JOB_ID = "search-index";
        public const string RECONCILE_RECURRING_JOB_ID = "search-reconcile";
        public const int LAST_ERROR_MAX_LENGTH = 500;
        public const int QUEUE_BATCH_SIZE = 100;
        // Mỗi lần lỗi chờ gấp đôi lần trước, tối đa một giờ
        public const int MAX_RETRY_DELAY_MINUTES = 60;

        // Lượt trước chưa xong thì lượt mới bỏ qua, không chờ
        public const string QUEUE_LOCK_NAME = "baoquan.SearchOutbox.Process";

        // Hồ sơ chờ quá lâu mà không có chữ nào được đọc thêm: thường do đứt mạng, kết nối chết còn giữ khoá hàng đợi
        public const int BLOCKED_MINUTES = 10;
        public const int BLOCKED_NOTIFY_INTERVAL_MINUTES = 60;
        public const string BLOCKED_BODY_FORMAT = "{0} hồ sơ chờ cập nhật, lâu nhất từ {1:HH:mm dd/MM}. Khoá hàng đợi đang bị giữ, có thể do đứt kết nối cơ sở dữ liệu";

        public const string REF_TYPE_REBUILD = "SearchIndex";
        public const string REF_ID_ALL = "all";
        public const string REBUILD_EXCLUSIVE_KEY = "SEARCH_REBUILD";
        public const int LOCK_POLL_SECONDS = 5;
        public const string PROGRESS_WAITING = "Chờ lượt cập nhật đang chạy";
        public const string PROGRESS_FORMAT = "{0:N0} / {1:N0} văn bản";
        public const string AUDIT_REBUILD_FORMAT = "Dựng lại toàn bộ chỉ mục tìm kiếm, tác vụ #{0}";

        public const string ERROR_PDF_FORMAT = "Không đọc được tệp PDF của văn bản {0}";
        public const string ERROR_SAVE = "Lỗi khi đưa lên máy chủ tìm kiếm";

        // Trạng thái máy chủ tìm kiếm hiện trên màn quản lý chỉ mục
        public const int STATE_ACTIVE = 1;
        public const int STATE_UNAVAILABLE = 2;
        public const int STATE_NOT_CONFIGURED = 3;
        // Chưa có chỉ mục, lượt cập nhật kế tiếp sẽ tạo
        public const int STATE_NO_INDEX = 4;

        // Trường của văn bản đưa lên tìm kiếm, kèm chế độ sử dụng để loại văn bản Mật
        public static readonly IReadOnlyList<string> DOCUMENT_ELEMENTS =
        [
            ArchiveConst.ELEMENT_CODE_NUMBER, ArchiveConst.ELEMENT_CODE_NOTATION, ArchiveConst.ELEMENT_ISSUED_DATE, ArchiveConst.ELEMENT_SUBJECT,
            ArchiveConst.ELEMENT_ORGAN_NAME, ArchiveConst.ELEMENT_KEYWORD, ArchiveConst.ELEMENT_MODE,
        ];

        // Nguồn chữ của một trang; trang chữ hỏng không đưa chữ lên tìm kiếm, chờ nhận dạng lại
        public const int TEXT_SOURCE_NONE = 0;
        public const int TEXT_SOURCE_PDF = 1;
        public const int TEXT_SOURCE_OCR = 2;
        public const int TEXT_SOURCE_BROKEN = 3;

        // Trang quét hỏng thật có 30–59% từ đúng âm tiết và từ 17% chữ cái đứng lẻ. Xét cả hai để không loại trang tiếng nước ngoài
        // (ít âm tiết đúng nhưng cũng ít chữ cái đứng lẻ)
        public const double BROKEN_SYLLABLE_RATIO = 0.6;
        public const double BROKEN_SINGLE_LETTER_RATIO = 0.15;
        // Ít từ quá thì tỷ lệ không có nghĩa
        public const int BROKEN_MIN_WORDS = 10;
        public const string WORD_PATTERN = @"\p{L}[\p{L}\p{M}]*";
        // Phụ âm đầu + vần + phụ âm cuối của một âm tiết tiếng Việt đã bỏ dấu
        public const string SYLLABLE_PATTERN = "^(ngh?|ch|gh|gi|kh|nh|ph|qu|th|tr|[bcdghklmnpqrstvx])?"
            + "(uye|uya|oai|oay|oeo|uay|uoi|uou|ieu|yeu|uyu|ai|ao|au|ay|eo|eu|ia|ie|iu|oa|oe|oi|oo|ua|ue|ui|uo|uu|uy|ye|a|e|i|o|u|y)"
            + "(ch|ng|nh|c|m|n|p|t)?$";
    }
}
