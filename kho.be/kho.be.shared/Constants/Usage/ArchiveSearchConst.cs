namespace kho.be.shared.Constants.Usage
{
    // Tra cứu hồ sơ đã công bố cho độc giả và bản đọc toàn văn (TT05 Đ37)
    public static class ArchiveSearchConst
    {
        public const int KEYWORD_MAX_LENGTH = 200;
        // API mở cho độc giả nên không cho lấy cả danh sách một lượt (cỡ trang -1)
        public const int PAGE_SIZE_MAX = 100;

        // Bản đọc: dòng tên cơ quan lưu trữ ở lề dưới, chính giữa mọi trang
        public const double READING_COPY_FONT_SIZE = 9;
        public const double READING_COPY_LINE_HEIGHT_RATIO = 1.5;
        public const double READING_COPY_BOTTOM_MARGIN = 14;
        public const byte READING_COPY_TEXT_GRAY = 110;
        public const string READING_COPY_FILE_NAME_FORMAT = "{0}.pdf";
        public const string INLINE_DISPOSITION_FORMAT = "inline; filename=\"{0}\"";
        public const string ARCHIVE_NAME_MISSING_LOG = "Thiếu cấu hình Archive:Name nên không tạo được bản đọc";
    }
}
