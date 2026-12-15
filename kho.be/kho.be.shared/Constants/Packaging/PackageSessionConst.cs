namespace kho.be.shared.Constants.Packaging
{
    public static class PackageSessionConst
    {
        public const string PENDING = "pending";
        public const string RUNNING = "running";
        public const string PASSED = "passed";
        public const string WARNING = "warning";
        public const string FAILED = "failed";
        public const string CANCELLED = "cancelled";

        public static readonly IReadOnlyList<string> CANCELLABLE_STATUSES = [PENDING, RUNNING];

        public const string FILE_ROLE_DATA = "data";
        public const string FILE_ROLE_EXCEL = "excel";
        public const string FILE_ROLE_DIP_AUTH = "dip-auth";

        public const int STATUS_MAX_LENGTH = 20;
        // Trần độ dài cột: mã gói / mã tài liệu 100, lý do lỗi phiên / file 2000, tóm tắt lỗi gói 4000
        public const int CODE_MAX_LENGTH = 100;
        public const int REASON_MAX_LENGTH = 2000;
        public const int ERROR_SUMMARY_MAX_LENGTH = 4000;
        public const string REASON_SEPARATOR = "; ";
        public const int MAX_FILES_PER_UPLOAD = 200;
        public const long MAX_UPLOAD_BYTES = 2L * 1024 * 1024 * 1024;
        public const long MAX_DOCUMENT_BYTES = 100L * 1024 * 1024;
        public const long MAX_MEDIA_BYTES = 1024L * 1024 * 1024;
        public const int UPLOAD_PARALLELISM = 4;
        public const int VERIFY_BATCH_SIZE = 200;
        public const int RETENTION_DAYS = 7;
        public const double HEADER_MATCH_THRESHOLD = 0.8;
        public const int DOC_ORDINAL_LENGTH = 7;

        public const string OBJECT_KEY_PREFIX = "packaging";
        public const string SOURCE_FOLDER = "source";
        public const string CLEANUP_RECURRING_JOB_ID = "package-session-cleanup";
        public const string VERIFY_FAILED_MESSAGE = "Lỗi hệ thống khi kiểm phiên đóng gói";
        public const string CANCELLED_MESSAGE = "Phiên đóng gói đã bị huỷ";
        // Phiên failed vì kết quả kiểm (gói / file lỗi) không có FailReason, câu này thay cho câu lỗi hệ thống
        public const string VERIFY_NOT_PASSED_FORMAT = "Phiên có gói hoặc file lỗi ({0} tài liệu lỗi), xem kết quả trên màn Kiểm tra & đóng gói";
        public const string VERIFY_PROGRESS_FORMAT = "Đã kiểm {0}/{1} tài liệu · lỗi {2} · cảnh báo {3}";
        public const string ALREADY_UPLOADED_REASON = "Đã tải ở đợt trước";
        public const string SYSTEM_FILE_REASON = "File hệ thống hoặc file tạm, bỏ qua";
        // File do hệ điều hành / Office tự sinh trong thư mục: so tên không phân biệt hoa thường; "~$" là file khoá khi đang mở tài liệu Office
        public static readonly IReadOnlySet<string> SYSTEM_FILE_NAMES = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Thumbs.db", ".DS_Store", "desktop.ini" };
        public const string OFFICE_LOCK_FILE_PREFIX = "~$";

        // Lý do bỏ / từ chối file lúc tải lên
        public const string LEGACY_EXCEL_REASON = "Excel định dạng cũ, lưu lại thành .xlsx";
        public const string EXTENSION_NOT_ACCEPTED_FORMAT = "Đuôi \"{0}\" không thuộc loại tài liệu của phiên";
        public const string FILE_TOO_LARGE_FORMAT = "File vượt {0} MB";

        // Lỗi một ô metadata; {0} là nhãn "Tên hiển thị (thẻ)"
        public const string FIELD_LABEL_FORMAT = "{0} ({1})";
        public const string FIELD_REQUIRED_FORMAT = "{0} bắt buộc nhập";
        public const string FIELD_TOO_LONG_FORMAT = "{0} vượt {1} ký tự";
        public const string FIELD_NOT_NUMBER_FORMAT = "{0} chỉ nhận chữ số: \"{1}\"";
        public const string FIELD_NOT_BOOLEAN_FORMAT = "{0} chỉ nhận 1 hoặc 0: \"{1}\"";
        public const string FIELD_DATE_INVALID_FORMAT = "{0} sai định dạng {1}: \"{2}\"";
        public const string FIELD_CODE_INVALID_FORMAT = "{0} có mã không hợp lệ: \"{1}\"";
        public const string SIP_HOSO_DOC_CODE_INVALID_FORMAT = "{0} phải là mã hồ sơ \"{1}\" + \".\" + {2} chữ số: \"{3}\"";
        public const string SIP_TAILIEU_DOC_CODE_INVALID_FORMAT = "{0} phải kết thúc bằng \".\" + {1} chữ số: \"{2}\"";

        // Lỗi / cảnh báo khi ghép Excel với file
        public const string FOLDER_MULTIPLE_EXCEL_FORMAT = "Thư mục \"{0}\" có {1} file Excel, chỉ được 1";
        public const string EXCEL_UNREADABLE_MESSAGE = "Không đọc được file Excel, chỉ nhận file .xlsx";
        public const string SHEET_MISSING_FORMAT = "Thiếu sheet \"{0}\"";
        public const string SHEET_MISSING_REQUIRED_FORMAT = "Sheet \"{0}\" thiếu cột bắt buộc: {1}";
        public const string DIP_PACKAGE_ROW_COUNT_FORMAT = "Sheet \"{0}\" của gói DIP phải có đúng 1 dòng, đang có {1}";
        public const string ROW_ERROR_FORMAT = "Dòng {0}: {1}";
        public const string PACKAGE_CODE_EMPTY_FORMAT = "Dòng {0}: mã gói trống";
        public const string PACKAGE_CODE_DUPLICATE_FORMAT = "Mã gói \"{0}\" trùng ở các dòng {1}";
        public const string EXCEL_NOT_FOUND_MESSAGE = "Không tìm thấy file Excel metadata áp dụng cho thư mục này";
        public const string EXCEL_INVALID_MESSAGE = "File Excel áp dụng cho thư mục này bị lỗi";
        public const string EXCEL_INVALID_WITH_PATH_FORMAT = "File Excel áp dụng cho thư mục này bị lỗi: {0}";
        public const string DIP_AUTH_NOT_PDFA_MESSAGE = "File xác thực không phải PDF/A";
        public const string ROW_NOT_FOUND_FORMAT = "Không có dòng metadata khớp tên file \"{0}\"";
        public const string DOC_KEY_MULTIPLE_ROWS_FORMAT = "Mã \"{0}\" khai ở nhiều dòng: {1}";
        public const string SHEET_ROW_FORMAT = "sheet \"{0}\" dòng {1}";
        public const string SHEET_ROW_ERROR_FORMAT = "Sheet \"{0}\" dòng {1}: {2}";
        public const string PDF_NOT_SIGNED_MESSAGE = "PDF chưa ký số";
        public const string PDF_NOT_PDFA_MESSAGE = "PDF không phải PDF/A";
        public const string DOC_KEY_DUPLICATE_FORMAT = "Trùng tên file \"{0}\" trong gói \"{1}\": {2}";
        public const string ROW_WITHOUT_FILE_FORMAT = "Sheet \"{0}\" dòng {1} (mã \"{2}\") chưa có file";
        public const string DIP_AUTH_MISSING_FORMAT = "Thiếu file xác thực \"{0}{1}\" cùng thư mục với Excel";
        public const string DOC_KEY_NOT_IN_PACKAGE_FORMAT = "Mã \"{0}\" không thuộc mã gói nào khai trong sheet \"{1}\"";
        public const string DOCUMENT_ROW_MISSING_FORMAT = "File Excel không còn dòng metadata của mã \"{0}\"";

        public const string PDFA_PART_PATTERN = @"pdfaid:part\s*=\s*[""'](\d)[""']|<pdfaid:part>\s*(\d)\s*</pdfaid:part>";
        public const string PDFA_CONFORMANCE_PATTERN = @"pdfaid:conformance\s*=\s*[""']([A-Za-z])[""']|<pdfaid:conformance>\s*([A-Za-z])\s*</pdfaid:conformance>";

        public const string EXCEL_EXTENSION = ".xlsx";
        public const string LEGACY_EXCEL_EXTENSION = ".xls";
        public const string PDF_EXTENSION = ".pdf";

        public const string FILE_CODE = "fileCode";
        public const string ARC_FILE_CODE = "arcFileCode";
        public const string REQUEST_ID = "requestID";
        public const string DOC_ID = "docId";
        public const string DOC_CODE = "docCode";
        public const string ARC_DOC_CODE = "arcDocCode";
        public const string DOC_ORDINAL = "docOrdinal";

        public static readonly IReadOnlyList<string> PACKAGE_CODE_ELEMENTS = [FILE_CODE, ARC_FILE_CODE, REQUEST_ID];
        public static readonly IReadOnlyList<string> SHORT_DATE_ELEMENTS = ["startDate", "endDate", "issuedDate"];
        public static readonly IReadOnlyList<int> SHORT_DATE_PACKAGE_TYPES = [PackageConst.AIP_HOSO, PackageConst.AIP_TAILIEU];
        // string[] vì DateTime.TryParseExact nhận mảng
        public static readonly string[] FULL_DATE_FORMATS = ["dd/MM/yyyy"];
        public static readonly string[] SHORT_DATE_FORMATS = ["dd/MM/yyyy", "MM/yyyy", "yyyy"];

        public static readonly IReadOnlyDictionary<string, string> MIME_TYPES = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [EXCEL_EXTENSION] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [PDF_EXTENSION] = "application/pdf",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".gif"] = "image/gif",
            [".tif"] = "image/tiff",
            [".tiff"] = "image/tiff",
            [".mp4"] = "video/mpeg",
            [".mpg"] = "video/mpeg",
            [".mpeg"] = "video/mpeg",
            [".avi"] = "video/x-msvideo",
            [".wmv"] = "video/x-ms-wmv",
            [".mov"] = "video/quicktime",
            [".qt"] = "video/quicktime",
            [".mp3"] = "audio/mpeg",
            [".wma"] = "audio/x-ms-wma",
            [".aac"] = "audio/aac",
            [".wav"] = "audio/wav",
        };

        public static readonly IReadOnlyDictionary<int, IReadOnlyList<string>> DATA_EXTENSIONS = new Dictionary<int, IReadOnlyList<string>>
        {
            [PackageSchemaConst.METADATA_TEXT] = [PDF_EXTENSION],
            [PackageSchemaConst.METADATA_PICTURE] = [".jpg", ".jpeg", ".png", ".gif", ".tif", ".tiff", PDF_EXTENSION],
            [PackageSchemaConst.METADATA_MEDIA] = [".mp4", ".mpg", ".mpeg", ".avi", ".wmv", ".mov", ".qt", ".mp3", ".wma", ".aac", ".wav"],
        };
    }
}
