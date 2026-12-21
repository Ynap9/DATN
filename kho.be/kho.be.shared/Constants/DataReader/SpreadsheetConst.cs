namespace kho.be.shared.Constants.DataReader
{
    public static class SpreadsheetConst
    {
        public const int FIRST_DATA_ROW_NUMBER = 2;

        public const string EXCEL_CONTENT_TYPE = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        public const string EXCEL_EXTENSION = ".xlsx";
        public const string EXCEL_DEFAULT_NAME = "Sheet1";
        public const int EXCEL_SHEET_NAME_MAX_LENGTH = 31;
        public const string EXCEL_TEMPLATE_FILE_SUFFIX = "_template";
        public const int EXCEL_FIRST_ROW_NUMBER = 1;
        public const int EXCEL_HEADER_ROW_INDEX = 1;
        public const int EXCEL_ADJUST_WIDTH_ROW_COUNT = 200;
        public const double EXCEL_MIN_COLUMN_WIDTH = 8;
        public const double EXCEL_MAX_COLUMN_WIDTH = 60;
        // Tờ bìa sổ: các dòng chữ căn giữa trên một vùng gộp
        public const string EXCEL_COVER_SHEET_NAME = "Bìa";
        public const int EXCEL_COVER_COLUMN_COUNT = 9;
        public const double EXCEL_COVER_COLUMN_WIDTH = 14;
        public const double EXCEL_COVER_FONT_SIZE = 13;
        public const double EXCEL_COVER_TITLE_FONT_SIZE = 20;
        public const int EXCEL_COVER_TITLE_GAP_ROWS = 8;
        public const double EXCEL_COLUMN_PADDING = 2;

        public const string FILE_EXPIRED_MESSAGE = "File không tồn tại hoặc đã hết hạn";
        public const string FILE_NOT_EXCEL_MESSAGE = "Không đọc được file, chỉ nhận file Excel .xlsx";
    }
}
