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
    }
}
