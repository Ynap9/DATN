namespace sh.be.shared.Constants.Ai
{
    public static class AiUsageConst
    {
        public const string SOURCE_PREVIEW = "PREVIEW";
        public const string SOURCE_BATCH = "BATCH";
        public const int SOURCE_MAX_LENGTH = 20;
        public const int ERROR_CODE_MAX_LENGTH = 50;
        public const string ERROR_SERVICE_UNAVAILABLE = "SERVICE_UNAVAILABLE";
        // Model đã đọc xong nhưng ghi dữ liệu văn bản lỗi: dòng sổ giữ token đã tốn, văn bản chưa coi là đã xong
        public const string ERROR_WRITE_FAILED = "WRITE_FAILED";
        // Lượt đọc kết thúc với các mã này chưa có kết quả dùng được nên tác vụ chạy lại đọc lại văn bản; mã khác (văn bản hỏng, model không trả gì) coi là đã xong
        public static readonly IReadOnlyList<string> RETRY_ERROR_CODES = [ERROR_SERVICE_UNAVAILABLE, ERROR_WRITE_FAILED, "TIMEOUT", "NETWORK", "RATE_LIMIT", "HTTP_5XX", "FILE_DOWNLOAD"];
    }
}
