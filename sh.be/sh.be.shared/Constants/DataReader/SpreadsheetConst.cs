namespace sh.be.shared.Constants.DataReader
{
    public static class SpreadsheetConst
    {
        public const int FIRST_DATA_ROW_NUMBER = 2;

        public const string EXCEL_EXTENSION = ".xlsx";
        public const string EXCEL_DEFAULT_NAME = "Sheet1";
        public const int EXCEL_SHEET_NAME_MAX_LENGTH = 31;
        public const string EXCEL_TEMPLATE_FILE_SUFFIX = "_template";
        public const int EXCEL_FIRST_ROW_NUMBER = 1;
        public const int EXCEL_HEADER_ROW_INDEX = 1;
        public const int EXCEL_ADJUST_WIDTH_ROW_COUNT = 200;
        public const double EXCEL_MIN_COLUMN_WIDTH = 8;
        public const double EXCEL_MAX_COLUMN_WIDTH = 60;
        public const string EXCEL_NUMBER_FORMAT = "#,##0";
        public const string EXCEL_DECIMAL_NUMBER_FORMAT = "#,##0.##";

        public const string GOOGLE_SHEET_URL_FORMAT = "https://docs.google.com/spreadsheets/d/{0}/edit";
        public const string GOOGLE_SPREADSHEET_MIME_TYPE = "application/vnd.google-apps.spreadsheet";
        public const string GOOGLE_CONSENT_PROMPT = "consent";
        public const string GOOGLE_SHEET_TITLE_FIELD = "title";
        public const string GOOGLE_SHEET_NAMES_FIELDS = "sheets.properties.title";
        public const string GOOGLE_SHEET_GRID_FIELDS = "sheets.properties(sheetId,title,gridProperties(rowCount,columnCount))";
        public const int GOOGLE_FIRST_SHEET_ID = 0;
        public const int GOOGLE_FIRST_ROW_INDEX = 1;
        public const string GOOGLE_ROW_DIMENSION = "ROWS";
        public const string GOOGLE_COLUMN_DIMENSION = "COLUMNS";
        public const int GOOGLE_WRITE_BATCH_ROW_COUNT = 5000;
    }
}
