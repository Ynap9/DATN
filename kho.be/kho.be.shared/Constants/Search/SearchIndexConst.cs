namespace kho.be.shared.Constants.Search
{
    public static class SearchIndexConst
    {
        public const int LAST_ERROR_MAX_LENGTH = 500;

        // Nguồn chữ của một trang; trang chữ hỏng không đưa chữ lên tìm kiếm, chờ nhận dạng lại
        public const int TEXT_SOURCE_NONE = 0;
        public const int TEXT_SOURCE_PDF = 1;
        public const int TEXT_SOURCE_OCR = 2;
        public const int TEXT_SOURCE_BROKEN = 3;
    }
}
