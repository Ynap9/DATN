namespace kho.be.shared.Constants.Search
{
    public static class SearchKeywordConst
    {
        public const int KEYWORD_MAX_LENGTH = 200;

        // Giới hạn lượt tìm toàn văn theo tài khoản
        public const string SEARCH_RATE_LIMIT_POLICY = "full-text-search";
        public const int SEARCH_LIMIT_PER_MINUTE = 60;

        public const int AUDIENCE_STAFF = 1;
        public const int AUDIENCE_READER = 2;

        public const int TAB_DOSSIER = 1;
        public const int TAB_CONTENT = 2;

        public static readonly IReadOnlyDictionary<int, string> AUDIENCE_NAMES = new Dictionary<int, string>
        {
            [AUDIENCE_STAFF] = "Cán bộ",
            [AUDIENCE_READER] = "Độc giả",
        };
        public static readonly IReadOnlyDictionary<int, string> TAB_NAMES = new Dictionary<int, string>
        {
            [TAB_DOSSIER] = "Hồ sơ",
            [TAB_CONTENT] = "Nội dung văn bản",
        };

        // Cùng người tìm lại cùng từ ở cùng thẻ trong khoảng này thì không ghi thêm
        public const int DUPLICATE_MINUTES = 5;
        public const int RETENTION_MONTHS = 12;
        public const string PURGE_RECURRING_JOB_ID = "search-keyword-purge";

        public const string SUGGEST_RATE_LIMIT_POLICY = "search-suggest";
        public const int SUGGEST_LIMIT_PER_MINUTE = 300;
        public const int SUGGEST_MIN_LENGTH = 1;
        public const int SUGGEST_MAX_ITEMS = 8;
        public const int SUGGEST_MAX_POPULAR = 3;
        // Khi đủ trích yếu để lấp phần còn lại
        public const int SUGGEST_MAX_TITLES = 2;
        // Từ mới có ít người tìm có thể là tên riêng của một vụ việc, gợi ý cho người khác là lộ việc người trước đang tìm
        public const int POPULAR_MIN_USERS = 3;

        public const int EXPORT_MAX_ROWS = 100000;
        public const string EXPORT_FILE_NAME_FORMAT = "TuKhoaDaTim_{0}_{1}.xlsx";
        public const string EXPORT_FILE_DATE_FORMAT = "yyyyMMdd";
        public const string EXPORT_SHEET_NAME = "Từ khoá đã tìm";
        public const string EXPORT_TIME_FORMAT = "dd/MM/yyyy HH:mm:ss";
        public static readonly IReadOnlyList<string> EXPORT_HEADERS = ["Thời điểm", "Người", "Tài khoản", "Nhóm", "Từ khoá", "Nơi tìm", "Kết quả"];
    }
}
