using kho.be.shared.Constants.Archive;

namespace kho.be.shared.Constants.Search
{
    public static class SearchIndexConst
    {
        public const string RECURRING_JOB_ID = "search-index";
        public const int LAST_ERROR_MAX_LENGTH = 500;
        public const int QUEUE_BATCH_SIZE = 100;
        // Mỗi lần lỗi chờ gấp đôi lần trước, tối đa một giờ
        public const int MAX_RETRY_DELAY_MINUTES = 60;

        // Lượt trước chưa xong thì lượt mới bỏ qua, không chờ
        public const string QUEUE_LOCK_NAME = "baoquan.SearchOutbox.Process";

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
    }
}
