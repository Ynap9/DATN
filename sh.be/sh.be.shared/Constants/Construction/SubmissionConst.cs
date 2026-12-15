namespace sh.be.shared.Constants.Construction
{
    public static class SubmissionConst
    {
        public const int NOT_CHECKED = 0;
        public const int CHECKED = 1;
        public const int RETURNED = 2;
        public static readonly IReadOnlyList<int> CHECK_STATUSES = [NOT_CHECKED, CHECKED, RETURNED];

        public const int QA_NOT_REVIEWED = 0;
        public const int QA_PASSED = 1;
        public const int QA_FAILED = 2;
        public static readonly IReadOnlyList<int> QA_STATUSES = [QA_NOT_REVIEWED, QA_PASSED, QA_FAILED];
        public static readonly IReadOnlyList<int> QA_RESULTS = [QA_PASSED, QA_FAILED];
        public const int QA_REASON_MAX_LENGTH = 1000;

        public const int QA_STATS_DEFAULT_DAYS = 30;
        public const int QA_STATS_MAX_DAYS = 366;
        public const string QA_STATS_ORDER_REVIEW = "review";
        public const string QA_STATS_ORDER_ACCURACY = "accuracy";
        public const string UNKNOWN_ENTRY_USER_NAME = "Không xác định";
        public const string DELETED_FIELD_NAME_SUFFIX = " (đã xoá)";
        public const string FIELD_NAME_WITH_DOCUMENT_TYPE_FORMAT = "{0} ({1})";
        public const string PAIR_KEY_SEPARATOR = ":";
        public const int TIMELINE_MAX_EVENTS = 500;
        public const string TIMELINE_EVENT_CHECK = "CHECK";
        public const string TIMELINE_EVENT_QA = "QA";
        public const string LATEST_WORKING_TYPE_CHECK = "CHECK";
        public const string LATEST_WORKING_TYPE_QA = "QA";
        public static readonly IReadOnlyList<string> LATEST_WORKING_TYPES = [LATEST_WORKING_TYPE_CHECK, LATEST_WORKING_TYPE_QA];

        public const int MAX_PAGE_SIZE = 200;
        public const int CHECK_NOTE_MAX_LENGTH = 1000;
        public const int PAGE_COUNT_MAX = 100000;
        public const int FIELD_VALUE_MAX_ITEMS = 200;
        // Cột SubmissionData.Data là nvarchar(4000): gộp / sắp gợi ý giá trị trên kiểu thường thay vì nvarchar(max), giá trị dài hơn bị chặn khi ghi
        public const int FIELD_DATA_MAX_LENGTH = 4000;
        public const int FIELD_DATA_TOO_LONG_CELLS_SHOWN = 20;
        public const int DELETE_MAX_ITEMS = 500;
        // Trần số văn bản mỗi lần xuất: Excel hạ thấp vì cả bảng và workbook nằm trong RAM; Google Sheet giữ giới hạn dòng của Excel
        public const int EXPORT_EXCEL_MAX_ROWS = 500_000;
        public const string EXPORT_EXCEL_TOO_MANY_ROWS_MESSAGE = "Số văn bản cần xuất vượt 500.000, hãy lọc bớt hoặc xuất ra Google Sheet";
        public const string EXPORT_EXCEL_CONTENT_TYPE = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        public const int EXPORT_SHEET_MAX_ROWS = 1_048_575;
        public const string EXPORT_SHEET_TOO_MANY_ROWS_MESSAGE = "Số văn bản cần xuất vượt quá 1048575, hãy lọc bớt";
        public const string EXPORT_OBJECT_KEY_PREFIX = "construction/submission-export";
        public const int EXPORT_DOWNLOAD_URL_MINUTES = 15;
        public const int SIGNED_FILE_URL_MINUTES = 15;
        public const int EXPORT_FILE_RETENTION_DAYS = 1;
        public const int EXPORT_CLEANUP_LOOKBACK_DAYS = 7;
        public const string EXPORT_CLEANUP_RECURRING_JOB_ID = "submission-export-cleanup";
        // Khoá độc quyền tác vụ xuất: Excel mỗi người một lần mỗi cặp; Sheet mỗi tab một người ghi
        public const string EXPORT_EXCEL_EXCLUSIVE_KEY_FORMAT = "export-excel:{0}:{1}:{2}";
        public const string EXPORT_SHEET_EXCLUSIVE_KEY_FORMAT = "export-sheet:{0}:{1}";
        // Mốc tiến độ xuất nền: đã đọc dữ liệu, đã dựng file / ghi tab dữ liệu, đã tải lên
        public const int EXPORT_PROGRESS_DATA_READ = 30;
        public const string EXPORT_PROGRESS_DATA_READ_TEXT = "Đã đọc dữ liệu";
        public const int EXPORT_PROGRESS_FILE_BUILT = 60;
        public const string EXPORT_PROGRESS_FILE_BUILT_TEXT = "Đã dựng file";
        public const string EXPORT_PROGRESS_SHEET_WRITTEN_TEXT = "Đã ghi tab dữ liệu";
        public const int EXPORT_PROGRESS_UPLOADED = 90;
        public const string EXPORT_PROGRESS_UPLOADED_TEXT = "Đã tải lên";
        public const string EXPORT_COLUMN_FILE_URL = "fileUrl";
        public const string EXPORT_COLUMN_CHECK_STATUS = "checkStatus";
        public const string EXPORT_COLUMN_CHECKED_BY = "checkedBy";
        public const string EXPORT_COLUMN_CHECKED_DATE = "checkedDate";
        public const string EXPORT_COLUMN_QA_STATUS = "qaStatus";
        public const string EXPORT_COLUMN_QA_BY = "qaBy";
        public const string EXPORT_COLUMN_QA_DATE = "qaDate";
        public const string EXPORT_COLUMN_QA_REASON = "qaReason";
        public const string EXPORT_COLUMN_MODIFIED_BY = "modifiedBy";
        public const string EXPORT_COLUMN_MODIFIED_DATE = "modifiedDate";
        public static readonly IReadOnlyList<string> EXPORT_COLUMNS =
            [EXPORT_COLUMN_FILE_URL, EXPORT_COLUMN_CHECK_STATUS, EXPORT_COLUMN_CHECKED_BY, EXPORT_COLUMN_CHECKED_DATE, EXPORT_COLUMN_QA_STATUS,
                EXPORT_COLUMN_QA_BY, EXPORT_COLUMN_QA_DATE, EXPORT_COLUMN_QA_REASON, EXPORT_COLUMN_MODIFIED_BY, EXPORT_COLUMN_MODIFIED_DATE];
        public const string EXPORT_DATE_FORMAT = "dd/MM/yyyy HH:mm:ss";
        public static readonly IReadOnlyList<string> EXPORT_BASE_HEADERS = ["STT", "Tên file", "Hồ sơ", "Hộp"];
        public static readonly IReadOnlyDictionary<string, string> EXPORT_COLUMN_HEADERS = new Dictionary<string, string>
        {
            { EXPORT_COLUMN_FILE_URL, "Đường dẫn" },
            { EXPORT_COLUMN_CHECK_STATUS, "Trạng thái kiểm tra" },
            { EXPORT_COLUMN_CHECKED_BY, "Người kiểm tra" },
            { EXPORT_COLUMN_CHECKED_DATE, "Thời gian kiểm tra" },
            { EXPORT_COLUMN_QA_STATUS, "Trạng thái QA" },
            { EXPORT_COLUMN_QA_BY, "Người QA" },
            { EXPORT_COLUMN_QA_DATE, "Thời gian QA" },
            { EXPORT_COLUMN_QA_REASON, "Lý do QA" },
            { EXPORT_COLUMN_MODIFIED_BY, "Người sửa cuối" },
            { EXPORT_COLUMN_MODIFIED_DATE, "Ngày sửa cuối" },
        };
        public static readonly IReadOnlyDictionary<int, string> CHECK_STATUS_NAMES = new Dictionary<int, string>
        {
            { NOT_CHECKED, "Chưa kiểm tra" },
            { CHECKED, "Đã kiểm tra" },
            { RETURNED, "Trả lại" },
        };
        public static readonly IReadOnlyDictionary<int, string> QA_STATUS_NAMES = new Dictionary<int, string>
        {
            { QA_NOT_REVIEWED, "Chưa QA" },
            { QA_PASSED, "Đạt" },
            { QA_FAILED, "Không đạt" },
        };

        public const int IMPORT_LOCK_TIMEOUT_MILLISECONDS = 5000;
        public const int IMPORT_AUDIT_CHANGED_CHECKED_MAX = 500;
        public const int IMPORT_EXCEL_MAX_BYTES = 20 * 1024 * 1024;
        public const int IMPORT_EXCEL_MAX_REQUEST_BYTES = IMPORT_EXCEL_MAX_BYTES + 5 * 1024 * 1024;
        public const string IMPORT_EXCEL_EXTENSION = ".xlsx";
        public const string IMPORT_EXCEL_CONTENT_TYPE = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        public const int IMPORT_EXCEL_MAX_ROWS = 100_000;
        public const string IMPORT_OBJECT_KEY_PREFIX = "construction/submission-import";
        // Tham số tác vụ nền import: nguồn và kiểu; khoá độc quyền theo cặp để mỗi cặp chỉ một import
        public const string IMPORT_SOURCE_GOOGLE = "GOOGLE";
        public const string IMPORT_SOURCE_EXCEL = "EXCEL";
        public const string IMPORT_MODE_APPEND = "APPEND";
        public const string IMPORT_MODE_BLANK = "BLANK";
        public const string IMPORT_MODE_OVERWRITE = "OVERWRITE";
        public const string IMPORT_EXCLUSIVE_KEY_FORMAT = "import:{0}:{1}";
        // Mốc tiến độ import nền: đã đọc nguồn (số dòng), đã dựng kế hoạch (số văn bản cần ghi), đã ghi (chờ chốt); bước ghi là một lô nên số chỉ đổi theo mốc
        public const int IMPORT_PROGRESS_SOURCE_READ = 30;
        public const string IMPORT_PROGRESS_SOURCE_READ_TEXT_FORMAT = "Đã đọc {0} dòng nguồn";
        public const int IMPORT_PROGRESS_PLAN_BUILT = 60;
        public const string IMPORT_PROGRESS_PLAN_BUILT_TEXT_FORMAT = "Đã dựng kế hoạch, cần ghi {0} văn bản";
        public const int IMPORT_PROGRESS_WRITTEN = 90;
        public const string IMPORT_PROGRESS_WRITTEN_TEXT_FORMAT = "Đã ghi {0} / {0} văn bản";
        // Khoá file Excel tải lên: {IMPORT_OBJECT_KEY_PREFIX}/{userId}/{...}/{tên file} — đúng 4 phần, phần thứ 2 là userId
        public const int IMPORT_EXCEL_FILE_KEY_PART_COUNT = 4;
        public const int IMPORT_EXCEL_FILE_KEY_USER_ID_INDEX = 1;
        public const int EXCEL_COLUMN_ALPHABET_LENGTH = 26;
        public const int ID_CHUNK_SIZE = 1000;
        public const int BULK_BATCH_SIZE = 100000;
        public const int BULK_TIMEOUT_SECONDS = 600;
        public const int PARALLEL_ROW_THRESHOLD = 5000;
        public const char KEY_SEPARATOR = '\u001F';
    }
}
