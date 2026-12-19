namespace kho.be.shared.Constants.Submission
{
    public static class SubmissionConst
    {
        // Trạng thái đăng ký nộp: 1–4, 9 do TN-A đổi; 5–8, 10 của các bước thu nộp sau, khai sẵn để màn hiện đúng tên
        public const int REGISTRATION_STATUS_DRAFT = 1;
        public const int REGISTRATION_STATUS_WAITING_CONFIRM = 2;
        public const int REGISTRATION_STATUS_NEED_REVISION = 3;
        public const int REGISTRATION_STATUS_AGREED = 4;
        public const int REGISTRATION_STATUS_SUBMITTING = 5;
        public const int REGISTRATION_STATUS_WAITING_RECEIVE = 6;
        public const int REGISTRATION_STATUS_PROCESSING = 7;
        public const int REGISTRATION_STATUS_PROPOSED = 8;
        public const int REGISTRATION_STATUS_REJECTED = 9;
        public const int REGISTRATION_STATUS_COMPLETED = 10;

        public static readonly IReadOnlyDictionary<int, string> REGISTRATION_STATUS_NAMES = new Dictionary<int, string>
        {
            [REGISTRATION_STATUS_DRAFT] = "Nháp",
            [REGISTRATION_STATUS_WAITING_CONFIRM] = "Chờ xác nhận",
            [REGISTRATION_STATUS_NEED_REVISION] = "Cần sửa mục lục",
            [REGISTRATION_STATUS_AGREED] = "Đã đồng ý",
            [REGISTRATION_STATUS_SUBMITTING] = "Đang nộp",
            [REGISTRATION_STATUS_WAITING_RECEIVE] = "Chờ tiếp nhận",
            [REGISTRATION_STATUS_PROCESSING] = "Đang xử lý",
            [REGISTRATION_STATUS_PROPOSED] = "Đã trình",
            [REGISTRATION_STATUS_REJECTED] = "Từ chối",
            [REGISTRATION_STATUS_COMPLETED] = "Hoàn thành",
        };

        // Cơ quan chỉ sửa thông tin và mục lục khi Nháp hoặc bị trả lại để sửa
        public static readonly IReadOnlyList<int> REGISTRATION_EDITABLE_STATUSES = [REGISTRATION_STATUS_DRAFT, REGISTRATION_STATUS_NEED_REVISION];

        // Loại mục lục quyết loại gói nộp (TT05 Đ20.3k): hồ sơ → SIP_hoso, tài liệu → SIP_tailieu
        public const int CATALOG_TYPE_DOSSIER = 1;
        public const int CATALOG_TYPE_DOCUMENT = 2;

        public static readonly IReadOnlyDictionary<int, string> CATALOG_TYPE_NAMES = new Dictionary<int, string>
        {
            [CATALOG_TYPE_DOSSIER] = "Mục lục hồ sơ",
            [CATALOG_TYPE_DOCUMENT] = "Mục lục tài liệu",
        };

        public static readonly IReadOnlyDictionary<int, string> CATALOG_PACKAGE_TYPES = new Dictionary<int, string>
        {
            [CATALOG_TYPE_DOSSIER] = "SIP_hoso",
            [CATALOG_TYPE_DOCUMENT] = "SIP_tailieu",
        };

        // d) Tài liệu giấy
        public const int PAPER_STATUS_SUBMITTED = 1;
        public const int PAPER_STATUS_NOT_SUBMITTED = 2;
        public const int PAPER_STATUS_OTHER = 3;

        public static readonly IReadOnlyDictionary<int, string> PAPER_STATUS_NAMES = new Dictionary<int, string>
        {
            [PAPER_STATUS_SUBMITTED] = "Đã nộp",
            [PAPER_STATUS_NOT_SUBMITTED] = "Chưa nộp",
            [PAPER_STATUS_OTHER] = "Khác",
        };

        // m) Cách thức nộp
        public const int SUBMIT_METHOD_DIRECT = 1;
        public const int SUBMIT_METHOD_ONLINE = 2;

        public static readonly IReadOnlyDictionary<int, string> SUBMIT_METHOD_NAMES = new Dictionary<int, string>
        {
            [SUBMIT_METHOD_DIRECT] = "Trực tiếp",
            [SUBMIT_METHOD_ONLINE] = "Trực tuyến",
        };

        // Lý do từ chối TT05 Đ21.3; c và d bắt buộc ghi chú (c: phương án xử lý và kế hoạch thu, d: lý do)
        public const int REJECT_REASON_WRONG_COMPONENT = 1;
        public const int REJECT_REASON_UNCLEAR = 2;
        public const int REJECT_REASON_OVER_CAPACITY = 3;
        public const int REJECT_REASON_OTHER = 4;

        public static readonly IReadOnlyDictionary<int, string> REJECT_REASON_NAMES = new Dictionary<int, string>
        {
            [REJECT_REASON_WRONG_COMPONENT] = "Không đúng thành phần hồ sơ, tài liệu nộp",
            [REJECT_REASON_UNCLEAR] = "Thông tin khai báo chưa rõ ràng, chưa đầy đủ",
            [REJECT_REASON_OVER_CAPACITY] = "Tổng dung lượng vượt quá năng lực xử lý của Hệ thống",
            [REJECT_REASON_OTHER] = "Trường hợp khác",
        };

        public static readonly IReadOnlyList<int> REJECT_REASONS_NOTE_REQUIRED = [REJECT_REASON_OVER_CAPACITY, REJECT_REASON_OTHER];

        // Mức độ tiếp cận ở mục lục hồ sơ theo bảng mã mode; 03 Mật không được nộp (Luật Lưu trữ 2024 Đ17.6)
        public const string ACCESS_MODE_PUBLIC = "01";
        public const string ACCESS_MODE_CONDITIONAL = "02";
        public const string ACCESS_MODE_SECRET = "03";
        public static readonly IReadOnlyList<string> ACCESS_MODES_ALLOWED = [ACCESS_MODE_PUBLIC, ACCESS_MODE_CONDITIONAL];

        // Nguồn gốc ở mục lục tài liệu theo bảng mã source: 0 Văn bản đi, 1 Văn bản đến
        public const string CATALOG_SOURCE_OUTGOING = "0";
        public const string CATALOG_SOURCE_INCOMING = "1";

        public const string REF_TYPE_REGISTRATION = "Registration";

        // Mã yêu cầu TT05 Đ20.3a: <STT trong năm>-<ký hiệu nộp>-<ký hiệu viết tắt cơ quan>-<số lần nộp>-<năm>, ký hiệu nộp trống thì bỏ khúc đó;
        // STT và số lần nộp 2 chữ số (quá 99 thì giữ nguyên số)
        public const string CODE_SEPARATOR = "-";
        public const string CODE_NUMBER_FORMAT = "D2";
        // Khoá cấp STT trong năm và số lần nộp: hai cơ quan gửi cùng lúc không trùng số
        public const string SUBMIT_LOCK_RESOURCE = "SubmissionRegistrationSubmit";

        // Hạn nộp vào lưu trữ lịch sử = 31/12 của (năm nộp vào lưu trữ hiện hành + số năm quy tắc)
        public const int DEADLINE_MONTH = 12;
        public const int DEADLINE_DAY = 31;
        public const string LATE_WARNING_FORMAT = "Năm nộp vào lưu trữ hiện hành {0} + {1} năm: hạn nộp vào lưu trữ lịch sử là {2}, {3}. Vẫn gửi được";
        public const string LATE_WARNING_OVERDUE = "đã quá";
        public const string LATE_WARNING_NEAR_FORMAT = "còn dưới {0} tháng";
        public const string DATE_FORMAT = "dd/MM/yyyy";

        public const int CODE_MAX_LENGTH = 100;
        public const int SUBMISSION_SYMBOL_MAX_LENGTH = 20;
        public const int PROPOSED_FONDS_NAME_MAX_LENGTH = 500;
        public const int PAPER_NOTE_MAX_LENGTH = 500;
        public const int CONTENT_SUMMARY_MAX_LENGTH = 2000;
        public const int CONTACT_NAME_MAX_LENGTH = 100;
        public const int CONTACT_TITLE_MAX_LENGTH = 100;
        public const int CONTACT_PHONE_MAX_LENGTH = 20;
        public const int CONTACT_EMAIL_MAX_LENGTH = 100;
        public const int LONG_TEXT_MAX_LENGTH = 2000;
        public const int DIGITIZATION_PROJECT_MAX_LENGTH = 500;
        public const int AGREED_TEXT_MAX_LENGTH = 1000;
        public const int FILE_NAME_MAX_LENGTH = 255;
        public const int OBJECT_KEY_MAX_LENGTH = 500;
        public const int TOTAL_SIZE_PRECISION = 18;
        public const int TOTAL_SIZE_SCALE = 2;
        public const int YEAR_MIN = 1900;
        public const int YEAR_MAX = 9999;

        public const int CATALOG_CODE_MAX_LENGTH = 100;
        public const int CATALOG_TITLE_MAX_LENGTH = 1000;
        public const int CATALOG_ACCESS_MODE_MAX_LENGTH = 30;
        public const int CATALOG_SOURCE_MAX_LENGTH = 1;
        public const int CATALOG_NOTE_MAX_LENGTH = 2000;
        public const int REVIEW_COMMENT_MAX_LENGTH = 2000;

        public const int HISTORY_REF_TYPE_MAX_LENGTH = 30;
        public const int HISTORY_NOTE_MAX_LENGTH = 2000;

        // Văn bản đề nghị nằm riêng theo đăng ký; mỗi lần tải lên một khoá mới, bản cũ xoá sau khi lưu
        public const string REQUEST_LETTER_OBJECT_KEY_FORMAT = "submission/registration/{0}/request-letter/{1}.pdf";

        // Nhập / tải mẫu mục lục Excel: dòng 1 là tiêu đề, cột theo đúng thứ tự dưới đây
        public const string CATALOG_IMPORT_OBJECT_KEY_FORMAT = "submission/registration/{0}/catalog-import/{1}.xlsx";
        public const string CATALOG_SHEET_NAME = "Mục lục";
        public const string CATALOG_TEMPLATE_FILE_NAME_FORMAT = "MauMucLuc_{0}.xlsx";
        public static readonly IReadOnlyList<string> CATALOG_DOSSIER_HEADERS =
            ["Số thứ tự", "Mã hồ sơ", "Tiêu đề hồ sơ", "Thời gian bắt đầu", "Thời gian kết thúc", "Số trang", "Mức độ tiếp cận", "Ghi chú"];
        public static readonly IReadOnlyList<string> CATALOG_DOCUMENT_HEADERS =
            ["Số thứ tự", "Mã gói tài liệu", "Tiêu đề gói", "Nguồn gốc", "Tổng số tài liệu trong gói", "Ghi chú"];
        public static readonly IReadOnlyDictionary<int, string> CATALOG_TEMPLATE_SUFFIXES = new Dictionary<int, string>
        {
            [CATALOG_TYPE_DOSSIER] = "HoSo",
            [CATALOG_TYPE_DOCUMENT] = "TaiLieu",
        };
        // Tải mục lục đang có (kèm ý kiến của kho) để đọc ngoài hệ thống
        public const string CATALOG_EXPORT_FILE_NAME_FORMAT = "MucLuc_{0}.xlsx";
        public const string CATALOG_REVIEW_COMMENT_HEADER = "Ý kiến của kho";
        public const string CATALOG_EXPORT_DATE_FORMAT = "dd/MM/yyyy";
        public const string EXCEL_EXTENSION = ".xlsx";
        public const string EXCEL_ERROR_SEPARATOR = "; ";
        public const int EXCEL_MAX_ERRORS_SHOWN = 20;
        public const string EXCEL_MORE_ERRORS_FORMAT = "còn {0} lỗi khác";
        public const string EXCEL_HEADER_INVALID_FORMAT = "Dòng tiêu đề phải đúng mẫu: {0}";
        public const string EXCEL_EMPTY = "Tệp không có dòng mục lục nào";

        // Câu kiểm từng dòng mục lục (dùng chung cho lưu bảng và nhập Excel)
        public const string CATALOG_ROW_ERROR_FORMAT = "Dòng {0}: {1}";
        public const string CATALOG_CODE_REQUIRED = "thiếu mã";
        public const string CATALOG_TITLE_REQUIRED = "thiếu tiêu đề";
        public const string CATALOG_TEXT_TOO_LONG_FORMAT = "{0} quá {1} ký tự";
        public const string CATALOG_DATE_INVALID_FORMAT = "{0} không đúng dạng ngày dd/MM/yyyy";
        public const string CATALOG_DATE_ORDER = "thời gian bắt đầu sau thời gian kết thúc";
        public const string CATALOG_NUMBER_INVALID_FORMAT = "{0} phải là số nguyên không âm";
        public const string CATALOG_ACCESS_MODE_INVALID = "mức độ tiếp cận chỉ nhận 01 Công khai hoặc 02 Có điều kiện";
        public const string CATALOG_ACCESS_MODE_REQUIRED = "thiếu mức độ tiếp cận";
        public const string CATALOG_SOURCE_INVALID = "nguồn gốc chỉ nhận 0 Văn bản đi hoặc 1 Văn bản đến";
        public const string CATALOG_SECRET_ROWS_FORMAT = "Mục lục có hồ sơ Mật ở dòng {0}, phải giải mật trước khi nộp";
        public const string CATALOG_DUPLICATE_CODE_FORMAT = "Mã {0} lặp ở các dòng {1}";
        public const string LABEL_CODE = "mã";
        public const string LABEL_TITLE = "tiêu đề";
        public const string LABEL_START_DATE = "thời gian bắt đầu";
        public const string LABEL_END_DATE = "thời gian kết thúc";
        public const string LABEL_PAGE_COUNT = "số trang";
        public const string LABEL_DOCUMENT_COUNT = "tổng số tài liệu";
        public const string LABEL_NOTE = "ghi chú";

        // Ô bắt buộc khi Gửi (câu 1004 ghép tên ô theo nhãn luật)
        public const string MISSING_FIELDS_FORMAT = "Thiếu thông tin bắt buộc: {0}";
        public const string FIELD_SEPARATOR = ", ";
        public const string FIELD_FONDS = "p) Phông lưu trữ hoặc tên phông đề nghị";
        public const string FIELD_CLASSIFICATION = "q) Phương án phân loại";
        public const string FIELD_CONTENT_SUMMARY = "e) Tóm tắt nội dung và thời gian khối tài liệu";
        public const string FIELD_PAPER_STATUS = "d) Tài liệu giấy";
        public const string FIELD_TOTAL_SIZE = "i) Tổng dung lượng";
        public const string FIELD_EXPECTED_SUBMIT_DATE = "l) Dự kiến thời gian nộp";
        public const string FIELD_SUBMIT_METHOD = "m) Cách thức nộp";
        public const string FIELD_CONTACT_NAME = "n) Họ và tên người đại diện";
        public const string FIELD_CONTACT_TITLE = "n) Chức vụ";
        public const string FIELD_CONTACT_PHONE = "n) Điện thoại";
        public const string FIELD_CONTACT_EMAIL = "n) Thư điện tử";
        public const string VALUE_INVALID_FORMAT = "{0} không hợp lệ";
        public const string TEXT_TOO_LONG_FORMAT = "{0} quá {1} ký tự";
        public const string LABEL_CATALOG_TYPE = "k) Loại mục lục";
        public const string LABEL_CURRENT_ARCHIVE_YEAR = "Năm nộp vào lưu trữ hiện hành";
        public const string LABEL_SUBMISSION_SYMBOL = "Ký hiệu nộp";
        public const string LABEL_PROPOSED_FONDS_NAME = "Tên phông đề nghị";
        public const string LABEL_PAPER_NOTE = "Ghi chú tài liệu giấy";
        public const string LABEL_SPECIAL_NOTE = "o) Ghi chú đặc biệt";
        public const string LABEL_DIGITIZATION_PROJECT = "Dự án số hoá nguồn";
        public const string LABEL_EXPECTED_SUBMIT_DATE = FIELD_EXPECTED_SUBMIT_DATE;
        public const string LABEL_TOTAL_SIZE = FIELD_TOTAL_SIZE;
        public const string LABEL_REVIEW_NOTE = "Ý kiến chung";
        public const string LABEL_COMMENT = "Ý kiến";
        public const string LABEL_AGREED_REQUIREMENT = "Yêu cầu";
        public const string LABEL_AGREED_METHOD = "Phương tiện, cách thức nộp";
        public const string LABEL_AGREED_TIME = "Thời gian nộp";
        public const string LABEL_REJECT_NOTE = "Ghi chú lý do từ chối";
        public const string AGREE_FIELD_REQUIRED_FORMAT = "Thiếu {0}";
        public const string AGREED_TIME_ORDER = "Thời gian nộp: ngày bắt đầu sau ngày kết thúc";
        public const string CHANGE_CATALOG_TYPE_HAS_ITEMS = "Đổi loại mục lục khi đã có dòng: lưu mục lục trống trước rồi đổi loại";

        // Lịch sử trạng thái và nhật ký thao tác
        public const string HISTORY_CODE_ISSUED_FORMAT = "Cấp mã {0}";
        public const string HISTORY_REJECT_FORMAT = "{0}{1}";
        public const string HISTORY_REJECT_NOTE_SEPARATOR = ": ";
        public const string AUDIT_CREATE_FORMAT = "Lập đăng ký nộp của cơ quan {0}";
        public const string AUDIT_UPDATE_FORMAT = "Sửa đăng ký nộp {0}";
        public const string AUDIT_CATALOG_FORMAT = "Lưu mục lục đăng ký nộp {0} ({1} dòng)";
        public const string AUDIT_REQUEST_LETTER_FORMAT = "Tải văn bản đề nghị của đăng ký nộp {0}";
        public const string AUDIT_SUBMIT_FORMAT = "Gửi đăng ký nộp {0}";
        public const string AUDIT_COMMENT_FORMAT = "Ghi ý kiến dòng {0} mục lục đăng ký nộp {1}";
        public const string AUDIT_RETURN_FORMAT = "Trả lại đăng ký nộp {0} để sửa mục lục";
        public const string AUDIT_AGREE_FORMAT = "Đồng ý đăng ký nộp {0}";
        public const string AUDIT_REJECT_FORMAT = "Từ chối đăng ký nộp {0}";
        public const string AUDIT_DELETE_FORMAT = "Xoá đăng ký nộp nháp của cơ quan {0}";
        // Đăng ký nháp chưa có mã: nhật ký / thông báo gọi theo Id
        public const string DRAFT_NAME_FORMAT = "#{0}";
    }
}
