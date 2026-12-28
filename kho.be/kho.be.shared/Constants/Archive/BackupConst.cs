namespace kho.be.shared.Constants.Archive
{
    // Sao lưu tài liệu lưu trữ số (TT05 Đ30–31, NĐ 113 Đ21–22): bộ thứ hai là bucket MinIO riêng, lượt sao lưu kèm bản CSDL
    public static class BackupConst
    {
        public const int KIND_INCREMENTAL = 1;
        public const int KIND_MONTHLY_FULL = 2;
        public const int KIND_THREE_YEAR_FULL = 3;

        public static readonly IReadOnlyDictionary<int, string> KIND_NAMES = new Dictionary<int, string>
        {
            [KIND_INCREMENTAL] = "Gia tăng",
            [KIND_MONTHLY_FULL] = "Đầy đủ hằng tháng",
            [KIND_THREE_YEAR_FULL] = "Đầy đủ 03 năm",
        };

        public const int TRIGGER_JOB = 1;
        public const int TRIGGER_MANUAL = 2;

        public static readonly IReadOnlyDictionary<int, string> TRIGGER_NAMES = new Dictionary<int, string>
        {
            [TRIGGER_JOB] = "Hệ thống",
            [TRIGGER_MANUAL] = "Thủ công",
        };

        public const int STATUS_RUNNING = 1;
        public const int STATUS_PASSED = 2;
        public const int STATUS_NOT_PASSED = 3;
        public const int STATUS_ERROR = 4;

        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_RUNNING] = "Đang chạy",
            [STATUS_PASSED] = "Đạt",
            [STATUS_NOT_PASSED] = "Không đạt",
            [STATUS_ERROR] = "Lỗi",
        };

        public const int CAUSE_HARDWARE = 1;
        public const int CAUSE_SOFTWARE = 2;
        public const int CAUSE_OTHER = 3;

        public static readonly IReadOnlyDictionary<int, string> CAUSE_NAMES = new Dictionary<int, string>
        {
            [CAUSE_HARDWARE] = "Phần cứng",
            [CAUSE_SOFTWARE] = "Phần mềm",
            [CAUSE_OTHER] = "Khác",
        };

        public const int INCIDENT_STATUS_NEW = 1;
        public const int INCIDENT_STATUS_RESTORING = 2;
        public const int INCIDENT_STATUS_RESTORED = 3;
        public const int INCIDENT_STATUS_ERROR = 4;

        public static readonly IReadOnlyDictionary<int, string> INCIDENT_STATUS_NAMES = new Dictionary<int, string>
        {
            [INCIDENT_STATUS_NEW] = "Mới ghi",
            [INCIDENT_STATUS_RESTORING] = "Đang phục hồi",
            [INCIDENT_STATUS_RESTORED] = "Đã phục hồi",
            [INCIDENT_STATUS_ERROR] = "Lỗi",
        };

        public const int KEY_MAX_LENGTH = 1024;
        public const int SHORT_TEXT_MAX_LENGTH = 500;
        public const int TEXT_MAX_LENGTH = 4000;

        // Nhịp sống của lượt: cập nhật tối đa mỗi 30 giây; quá 15 phút không cập nhật thì coi là gián đoạn, khoá ghi tự nhả
        public const int HEARTBEAT_INTERVAL_SECONDS = 30;
        public const int HEARTBEAT_TIMEOUT_MINUTES = 15;
        // Bộ lọc khoá ghi đọc lại trạng thái tối đa mỗi 5 giây
        public const int LOCK_CACHE_SECONDS = 5;
        // Chờ tác vụ nền khác chạy xong trước khi chép (TT05 Đ30, NĐ 113 Đ21.2)
        public const int WAIT_TASKS_TIMEOUT_MINUTES = 30;
        public const int WAIT_POLL_SECONDS = 10;
        // Lượt Đầy đủ của job tháng tự nâng thành loại 3 khi lượt loại 3 Đạt gần nhất đã quá 3 năm hoặc chưa có
        public const int THREE_YEAR_FULL_YEARS = 3;
        // Lùi mốc lọc Gia tăng phòng đồng hồ MinIO lệch với máy chạy API
        public const int INCREMENTAL_CLOCK_MARGIN_MINUTES = 10;
        public const int SQL_COMMAND_TIMEOUT_SECONDS = 6 * 60 * 60;
        public const int FILE_URL_LIFETIME_MINUTES = 10;
        public const int YEAR_MIN = 2000;
        public const int YEAR_MAX = 9999;

        // Lệnh sao lưu CSDL: tên CSDL và đường dẫn truyền bằng tham số
        public const string SQL_PARAM_DATABASE = "@database";
        public const string SQL_PARAM_PATH = "@path";
        public const string SQL_BACKUP_FULL = "BACKUP DATABASE @database TO DISK = @path WITH CHECKSUM, INIT";
        public const string SQL_BACKUP_DIFFERENTIAL = "BACKUP DATABASE @database TO DISK = @path WITH CHECKSUM, INIT, DIFFERENTIAL";
        public const string SQL_VERIFY = "RESTORE VERIFYONLY FROM DISK = @path WITH CHECKSUM";
        // OPENROWSET không nhận tham số cho đường dẫn nên phải ghép câu lệnh
        public const string SQL_READ_FILE = "DECLARE @sql nvarchar(max) = N'SELECT BulkColumn FROM OPENROWSET(BULK N''' + REPLACE(@path, N'''', N'''''') + N''', SINGLE_BLOB) f'; EXEC (@sql)";
        public const string LOG_TABLE_FIELD = "NhatKySaoLuu";

        public const string REF_TYPE_RUN = "BackupRun";
        public const string REF_TYPE_INCIDENT = "BackupIncident";
        public const string EXCLUSIVE_KEY_RUN = "BACKUP_RUN";
        public const string EXCLUSIVE_KEY_RESTORE = "BACKUP_RESTORE";
        public const string RECURRING_INCREMENTAL_JOB_ID = "backup-incremental";
        public const string RECURRING_FULL_JOB_ID = "backup-full";
        public const string RECURRING_PURGE_JOB_ID = "backup-purge";

        // Đường dẫn trên bộ thứ hai: backup/{yyyyMMdd-HHmmss}-{kind}/ + object key gốc; bản CSDL và manifest trong cùng thư mục lượt
        public const string PREFIX_FORMAT = "backup/{0:yyyyMMdd-HHmmss}-{1}/";
        public const string DATABASE_FOLDER = "database/";
        public const string DATABASE_FILE_NAME_FORMAT = "{0}_{1:yyyyMMdd-HHmmss}_{2}.bak";
        // API không xoá được tệp trên máy SQL Server nên mọi lượt ghi đè cùng một tệp
        public const string REMOTE_DATABASE_FILE_NAME_FORMAT = "{0}_kho_backup.bak";
        public const string MANIFEST_FILE_NAME = "manifest.json";
        public const string MANIFEST_CONTENT_TYPE = "application/json";
        public const string DATABASE_CONTENT_TYPE = "application/octet-stream";

        public const string PROGRESS_WAITING_FORMAT = "Chờ {0} tác vụ nền khác chạy xong";
        public const string PROGRESS_DATABASE = "Sao lưu cơ sở dữ liệu";
        public const string PROGRESS_LISTING = "Liệt kê tệp cần chép";
        public const string PROGRESS_COPY_FORMAT = "Đã chép {0}/{1} tệp";
        public const string PROGRESS_CHECK = "Kiểm kết quả sao lưu";
        public const string PROGRESS_RESTORE_FORMAT = "Đã phục hồi {0}/{1} tệp";
        public const int PROGRESS_COPY_START = 10;
        public const int PROGRESS_COPY_END = 90;
        public const int PROGRESS_CHECK_PERCENT = 95;

        // Kết quả kiểm (TT05 Đ30.3d)
        public const string CHECK_PASSED_FORMAT = "Đủ {0} tệp trên bộ thứ hai, đúng dung lượng; bản cơ sở dữ liệu đạt RESTORE VERIFYONLY";
        public const string CHECK_MISSING_FORMAT = "Thiếu {0} tệp trên bộ thứ hai: {1}";
        public const string CHECK_SIZE_FORMAT = "Lệch dung lượng {0} tệp: {1}";
        public const string CHECK_DATABASE_MISSING = "Không thấy bản cơ sở dữ liệu đúng dung lượng trên bộ thứ hai";
        public const string CHECK_VERIFY_FAILED_FORMAT = "Bản cơ sở dữ liệu không đạt RESTORE VERIFYONLY: {0}";
        public const int CHECK_LIST_LIMIT = 10;
        public const string NOTE_SEPARATOR = "; ";
        public const string LIST_SEPARATOR = ", ";
        // Lỗi từng tệp của lượt Không đạt
        public const int FILE_ERROR_MISSING = 1;
        public const int FILE_ERROR_SIZE = 2;

        public static readonly IReadOnlyDictionary<int, string> FILE_ERROR_NAMES = new Dictionary<int, string>
        {
            [FILE_ERROR_MISSING] = "Thiếu",
            [FILE_ERROR_SIZE] = "Lệch dung lượng",
        };
        public const string ERROR_INTERRUPTED = "Lượt sao lưu bị gián đoạn";
        public const string ERROR_UNEXPECTED_FORMAT = "Lỗi khi sao lưu: {0}";
        public const string RESTORE_ERROR_INTERRUPTED = "Phục hồi tệp bị gián đoạn";

        public const string NOTIFY_NOT_PASSED_FORMAT = "Lượt sao lưu #{0} ({1}) không đạt: {2}";
        public const string NOTIFY_ERROR_FORMAT = "Lượt sao lưu #{0} ({1}) lỗi: {2}";

        public const string AUDIT_START_FORMAT = "Sao lưu ngay lượt #{0} ({1})";
        public const string AUDIT_REPORT_FORMAT = "Cập nhật biên bản lượt sao lưu #{0}";
        public const string AUDIT_PURGE_FORMAT = "Dọn tệp {0} lượt sao lưu theo chu kỳ giữ";
        public const string AUDIT_INCIDENT_CREATE_FORMAT = "Ghi sự cố #{0}";
        public const string AUDIT_INCIDENT_UPDATE_FORMAT = "Cập nhật sự cố #{0}";
        public const string AUDIT_RESTORE_FORMAT = "Phục hồi tệp sự cố #{0} từ lượt sao lưu #{1}";
        public const string AUDIT_DATABASE_RESTORE_FORMAT = "Ghi phục hồi cơ sở dữ liệu sự cố #{0}";

        // Nhật ký / biên bản (TT05 PL VII mẫu 02, 03, 04)
        public const string DATE_TIME_FORMAT = "dd/MM/yyyy HH:mm";
        public const string FILE_DATE_FORMAT = "yyyyMMdd";
        public const string TIME_RANGE_FORMAT = "{0} - {1}";
        public const string SYSTEM_NAME = "Hệ thống";
        public const string LOG_CONTENT_FORMAT = "{0} ({1}): {2} tệp ({3}), bản cơ sở dữ liệu {4}; {5}";
        public const string REPORT_PRIMARY_FORMAT = "Kho file chính (bucket {0})";
        public const string REPORT_CONTENT_FORMAT = "{0} tệp tài liệu lưu trữ số và bản sao lưu cơ sở dữ liệu {1}";
        public const string REPORT_SIZE_FORMAT = "Tệp: {0}; cơ sở dữ liệu: {1}";
        public const string NO_ERROR = "Không";
        public const string EMPTY_TEXT = "—";
        public static readonly string[] BYTE_UNITS = ["B", "KB", "MB", "GB", "TB"];
        public const string LOG_FILE_NAME_FORMAT = "NhatKySaoLuu_{0}_{1}.pdf";
        public const string RUN_REPORT_FILE_NAME_FORMAT = "BienBanSaoLuu_{0}.pdf";
        public const string INCIDENT_REPORT_FILE_NAME_FORMAT = "BienBanSuCo_{0}.pdf";
        public const string PROCESS_ZIP_FILE_NAME_FORMAT = "HoSoQuaTrinhSaoLuu_{0}_{1}.zip";
        public const string ZIP_CONTENT_TYPE = "application/zip";
        public const string QUARTER_FILE_NAME_FORMAT = "BaoCaoSaoLuu_Quy{1}_{0}.xlsx";
        public const string QUARTER_SHEET_NAME = "Bao cao quy";
        public static readonly string[] QUARTER_HEADERS =
            ["Loại", "Mã", "Thời gian", "Phương thức / nguyên nhân", "Trạng thái", "Số tệp", "Dung lượng", "Lỗi / mô tả", "Khắc phục / kết quả"];
        public const string QUARTER_ROW_RUN = "Lượt sao lưu";
        public const string QUARTER_ROW_INCIDENT = "Sự cố";
        public const int QUARTER_MIN = 1;
        public const int QUARTER_MAX = 4;
        public const int MONTHS_PER_QUARTER = 3;

        // Phục hồi tệp (TT05 Đ31.4–31.5)
        public const int RESTORE_RESULT_PENDING = 0;
        public const int RESTORE_RESULT_OK = 1;
        public const int RESTORE_RESULT_MISMATCH = 2;
        public const int RESTORE_RESULT_MISSING = 3;
        public const int RESTORE_RESULT_ERROR = 4;

        public static readonly IReadOnlyDictionary<int, string> RESTORE_RESULT_NAMES = new Dictionary<int, string>
        {
            [RESTORE_RESULT_PENDING] = "Chưa phục hồi",
            [RESTORE_RESULT_OK] = "Đã phục hồi, khớp SHA-256",
            [RESTORE_RESULT_MISMATCH] = "Lệch SHA-256, không ghi",
            [RESTORE_RESULT_MISSING] = "Không có trong bản sao lưu",
            [RESTORE_RESULT_ERROR] = "Lỗi khi chép",
        };

        // Ghi kết quả từng tệp xuống CSDL trong lúc chạy tối đa mỗi 2 giây để màn sự cố hiện tiến độ từng hồ sơ
        public const int RESTORE_SAVE_INTERVAL_SECONDS = 2;
        public const string RESTORE_CHECK_FORMAT = "Kiểm SHA-256 sau phục hồi: {0} tệp khớp, {1} lệch, {2} không có trong bản sao lưu, {3} lỗi";
        public const string REPLICATION_DETAIL_FORMAT = "Phục hồi {0} tệp từ lượt sao lưu #{1} (sự cố #{2})";
        public const string INCIDENT_FILE_FORMAT = "Lượt sao lưu #{0} ({1}): {2}";
        public const string INCIDENT_REASON_FORMAT = "{0}: {1}";
        public const string INCIDENT_FILE_ROW = "Phục hồi tệp từ bộ sao lưu thứ hai";
        public const string INCIDENT_DATABASE_ROW = "Phục hồi cơ sở dữ liệu (ngoài hệ thống)";
        public const string FILE_COUNT_FORMAT = "{0} tệp";
        public const string INCIDENT_DATABASE_NOTE_FORMAT = "{0}: {1}";
        public const string FAILED_FILE_FORMAT = "{0} ({1})";
        // Xuất lịch sử hồ sơ (NĐ 113 Đ21.1)
        public const string HISTORY_TITLE = "LỊCH SỬ HỒ SƠ LƯU TRỮ";
        public const string HISTORY_SUBTITLE_FORMAT = "Hồ sơ {0} - {1}";
        public static readonly string[] HISTORY_COLUMNS = ["STT", "Thời gian", "Loại", "Nội dung", "Người thực hiện"];
        public static readonly double[] HISTORY_WEIGHTS = [0.6, 1.6, 1.6, 5, 1.8];
        public const string HISTORY_KIND_EVENT = "Sự kiện bảo quản";
        public const string HISTORY_KIND_EDIT = "Sửa đặc tả";
        public const string HISTORY_KIND_ACCESS = "Truy cập";
        public const string HISTORY_EVENT_FORMAT = "{0} ({1}){2}";
        public const string HISTORY_OUTCOME_FAILURE = ", không thành công";
        public const string HISTORY_EDIT_FORMAT = "{0} {1}: {2}{3}";
        public const string HISTORY_REASON_FORMAT = ". Lý do: {0}";
        public const string HISTORY_EVENT_NO_DETAIL_FORMAT = "{0}{1}";
        public static readonly IReadOnlyDictionary<int, string> HISTORY_EDIT_KIND_NAMES = new Dictionary<int, string>
        {
            { ArchiveEditLogConst.KIND_EDIT, "Sửa" },
            { ArchiveEditLogConst.KIND_RESTORE, "Khôi phục" },
            { ArchiveEditLogConst.KIND_MOVE_GROUP, "Chuyển nhóm" },
        };
        public const string HISTORY_TARGET_DOSSIER = "hồ sơ";
        public const string HISTORY_TARGET_DOCUMENT_FORMAT = "văn bản {0}";
        public const string HISTORY_CHANGE_FORMAT = "{0}: {1} → {2}";
        public const string HISTORY_SUBTITLE_NOTE_FORMAT = "{0}. {1}";
        public const string HISTORY_ACCESS_FORMAT = "{0}{1}";
        public const string HISTORY_ACCESS_DOCUMENT_FORMAT = " - văn bản {0}";
        public const int HISTORY_ACCESS_LIMIT = 5000;
        public const string HISTORY_ACCESS_TRUNCATED_FORMAT = "Chỉ in {0} lượt truy cập gần nhất trên tổng {1} lượt";
        public const string HISTORY_FILE_NAME_FORMAT = "LichSuHoSo_{0}.pdf";
    }
}
