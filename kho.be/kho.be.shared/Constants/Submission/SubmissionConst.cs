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

        // Mã yêu cầu đủ 5 thành phần TT05 Đ20.3a, bốn khúc đầu theo ví dụ altRecordID của thông tư (NL.BNV.2023.01):
        // NL.<ký hiệu viết tắt cơ quan>.<năm>.<STT trong năm>.<số lần nộp>.<ký hiệu nộp>, ký hiệu nộp trống thì bỏ khúc cuối;
        // STT và số lần nộp 2 chữ số (quá 99 thì giữ nguyên số)
        public const string CODE_PREFIX = "NL";
        public const string CODE_SEPARATOR = ".";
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
        // Cột TotalSize là decimal(18, 2): phần nguyên tối đa 16 chữ số
        public const decimal TOTAL_SIZE_UPPER_BOUND = 10_000_000_000_000_000m;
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

        // Nộp gói theo đăng ký đã đồng ý (TT05 Đ22): nộp khi Đã đồng ý / Đang nộp; gói đầu đưa đăng ký sang Đang nộp
        public static readonly IReadOnlyList<int> PACKAGE_UPLOAD_STATUSES = [REGISTRATION_STATUS_AGREED, REGISTRATION_STATUS_SUBMITTING];
        public const string PACKAGE_ZIP_KEY_FORMAT = "submission/{0}/zip/{1}_{2}";
        public const string SUBMISSION_FILE_PREFIX_FORMAT = "submission/{0}/files/{1}/";
        public const string SUBMISSION_FILE_KEY_FORMAT = "submission/{0}/files/{1}/{2}.pdf";
        public const string HISTORY_FIRST_PACKAGE = "Nộp gói đầu tiên";
        public const string HISTORY_CATALOG_COMPLETE = "Đã nộp đủ hồ sơ theo mục lục";
        public const string AUDIT_PACKAGE_UPLOAD_FORMAT = "Nộp {1} gói cho đăng ký {0}";
        public const string AUDIT_PACKAGE_DELETE_FORMAT = "Xoá gói lỗi {1} của đăng ký {0}";
        // Câu lỗi / cảnh báo trong gói (ghi ở ErrorsJson / WarningsJson, không phải mã lỗi)
        public const string PACKAGE_FOLDER_FORMAT = "{0}: {1}";
        public const string PACKAGE_UPLOAD_FAILED = "Tải gói lên không thành công, vui lòng nộp lại";
        public const string PACKAGE_INTERRUPTED = "Kiểm gói bị gián đoạn, vui lòng xoá gói và nộp lại";
        public const string PACKAGE_TYPE_MISMATCH_FORMAT = "Đăng ký có mục lục {0} chỉ nhận gói {1}";
        public const string PACKAGE_CODE_NOT_IN_CATALOG_FORMAT = "Mã {0} không có trong mục lục đã đồng ý";
        public const string PACKAGE_CODE_DUPLICATE_IN_ZIP_FORMAT = "Mã {0} có ở hai thư mục gói trong cùng ZIP";
        public const string PACKAGE_CODE_ALREADY_SUBMITTED_FORMAT = "Hồ sơ {0} đã nộp ở gói {1}";
        public const string PACKAGE_CODE_OUT_OF_RANGE_FORMAT = "Mã {0} (số {1}) nằm ngoài khoảng {2}–{3} đã khai";
        public const string PACKAGE_RANGE_MISSING_FORMAT = "Thiếu {0} hồ sơ trong khoảng {1}–{2} đã khai: {3}";
        public const string PACKAGE_ACCESS_MODE_DIFF_FORMAT = "{0}: chế độ sử dụng {1} khác mục lục ({2})";
        public const string PACKAGE_PAGE_COUNT_DIFF_FORMAT = "{0}: số trang {1} khác mục lục ({2})";
        public const string SIGNATURE_MISSING_FORMAT = "Văn bản {0}: chưa ký số";
        public const string SIGNATURE_INVALID_FORMAT = "Văn bản {0}: chữ ký số không hợp lệ ({1})";
        public const string SIGNATURE_UNKNOWN_FORMAT = "Văn bản {0}: chưa xác định được chữ ký số ({1})";
        public const string SIGNATURE_UNREADABLE_FORMAT = "Văn bản {0}: không đọc được PDF để kiểm chữ ký số";
        public const string MESSAGE_SEPARATOR = "; ";
        public const int RANGE_MISSING_CODES_SHOWN = 20;
        public const string CHECK_PROGRESS_FORMAT = "Đã kiểm {0}/{1} gói";
        public const string CHECK_RESULT_FORMAT = "{0} gói hợp lệ, {1} gói lỗi. {2}";
        public const string RECONCILE_MISSING_FORMAT = "Chưa đủ, thiếu {0} hồ sơ";
        public const string RECONCILE_COMPLETE = "Đã đủ, chờ kho tiếp nhận";

        // Tài liệu kèm theo (TT05 Đ22.1a): sửa được tới khi đăng ký Đã trình
        public const int ATTACHMENT_KIND_UNIT_HISTORY = 1;
        public const int ATTACHMENT_KIND_FONDS_HISTORY = 2;
        public const int ATTACHMENT_KIND_CLASSIFICATION_PLAN = 3;
        public const int ATTACHMENT_KIND_APPRAISAL_GUIDE = 4;

        public static readonly IReadOnlyDictionary<int, string> ATTACHMENT_KIND_NAMES = new Dictionary<int, string>
        {
            [ATTACHMENT_KIND_UNIT_HISTORY] = "Lịch sử đơn vị hình thành phông",
            [ATTACHMENT_KIND_FONDS_HISTORY] = "Lịch sử phông / khối tài liệu",
            [ATTACHMENT_KIND_CLASSIFICATION_PLAN] = "Phương án phân loại",
            [ATTACHMENT_KIND_APPRAISAL_GUIDE] = "Hướng dẫn xác định giá trị tài liệu",
        };
        public static readonly IReadOnlyList<string> ATTACHMENT_EXTENSIONS = [".pdf", ".docx", ".xlsx"];
        public static readonly IReadOnlyList<int> ATTACHMENT_EDIT_STATUSES =
            [REGISTRATION_STATUS_AGREED, REGISTRATION_STATUS_SUBMITTING, REGISTRATION_STATUS_WAITING_RECEIVE, REGISTRATION_STATUS_PROCESSING];
        public const string ATTACHMENT_KEY_FORMAT = "submission/{0}/attachments/{1}_{2}";
        public const string ATTACHMENT_MIME_TYPE = "application/octet-stream";
        public const int ATTACHMENT_URL_MINUTES = 10;
        public const string AUDIT_ATTACHMENT_UPLOAD_FORMAT = "Tải tài liệu kèm theo {1} của đăng ký {0}";
        public const string AUDIT_ATTACHMENT_DELETE_FORMAT = "Xoá tài liệu kèm theo {1} của đăng ký {0}";

        // Biên bản thu nộp khi nộp trực tiếp (TT05 Đ22.2đ, mẫu BB_NHANGOI)
        public const int HANDOVER_SHORT_TEXT_MAX_LENGTH = 255;
        public const int HANDOVER_DEVICE_COUNT_MAX = 1000;
        public const string HANDOVER_FIELD_SYMBOL = "Số, ký hiệu";
        public const string HANDOVER_FIELD_PLACE = "Địa danh";
        public const string HANDOVER_FIELD_TIME = "Thời gian giao nhận";
        public const string HANDOVER_FIELD_DEVICE_COUNT = "Tổng số thiết bị";
        public const string HANDOVER_FIELD_DEVICE_DESCRIPTION = "Mô tả thiết bị";
        public const string HANDOVER_FIELD_DELIVERED_BY = "Người giao";
        public const string HANDOVER_FIELD_RECEIVED_BY = "Người nhận";
        public const string HANDOVER_FIELD_NOTE = "Ghi chú";
        public const string HANDOVER_SUBMISSION_NO_FORMAT = "00";
        // "09 giờ 30, ngày 19 tháng 12 năm 2026" như mẫu xem trước của BB_NHANGOI
        public const string HANDOVER_TIME_FORMAT = "HH 'giờ' mm', ngày' dd 'tháng' MM 'năm' yyyy";
        public const string HANDOVER_SIZE_GB_FORMAT = "{0:N1} GB";
        public const string HANDOVER_SIZE_MB_FORMAT = "{0:N1} MB";
        public const string HANDOVER_SIZE_KB_FORMAT = "{0:N1} KB";
        // Ghi chú bỏ trống in chữ này: mẫu in {{TenTruong}} cho trường không có giá trị
        public const string HANDOVER_NOTE_EMPTY = "Không";
        public const string HANDOVER_CULTURE = "vi-VN";
        public const long BYTES_PER_KB = 1024L;
        public const long BYTES_PER_MB = 1024L * 1024;
        public const long BYTES_PER_GB = 1024L * 1024 * 1024;
        public const string HANDOVER_FILE_NAME_FORMAT = "BienBanThuNop_{0}.docx";
        // Kết quả xử lý nghiệp vụ từng văn bản / hồ sơ (TT05 Đ24.3)
        public const int REVIEW_RESULT_PASSED = 1;
        public const int REVIEW_RESULT_FAILED = 2;
        public static readonly IReadOnlyDictionary<int, string> REVIEW_RESULT_NAMES = new Dictionary<int, string>
        {
            [REVIEW_RESULT_PASSED] = "Đạt",
            [REVIEW_RESULT_FAILED] = "Không đạt",
        };
        public const int REVIEW_REASON_MAX_LENGTH = 2000;
        // Danh sách Tiếp nhận: đăng ký từ Chờ tiếp nhận trở đi (bỏ Từ chối ở bước đăng ký)
        public static readonly IReadOnlyList<int> RECEIVE_STATUSES =
            [REGISTRATION_STATUS_WAITING_RECEIVE, REGISTRATION_STATUS_PROCESSING, REGISTRATION_STATUS_PROPOSED, REGISTRATION_STATUS_COMPLETED];
        // Hạn phê duyệt chỉ còn ý nghĩa khi chưa duyệt xong
        public static readonly IReadOnlyList<int> APPROVAL_PENDING_STATUSES = [REGISTRATION_STATUS_PROCESSING, REGISTRATION_STATUS_PROPOSED];
        public const string HISTORY_RECEIVED = "Tiếp nhận";
        public const string HISTORY_SUBMITTED_FOR_APPROVAL = "Trình phê duyệt";
        public const string REVIEW_DUPLICATE_REJECT_FORMAT = "Trùng hồ sơ đã có trong kho: {0}";
        // Lý do không đạt của văn bản ghi theo số thứ tự trong mã văn bản (".01")
        public const string REVIEW_DOCUMENT_REASON_FORMAT = "Văn bản .{0}: {1}";
        public const string REVIEW_REASON_SEPARATOR = "; ";
        public const string REVIEW_INCOMPLETE_FORMAT = "Còn {0} hồ sơ chưa đánh giá xong ({1} văn bản chưa đánh giá)";
        public const string DUPLICATE_UNDECIDED_FORMAT = "Còn {0} hồ sơ trùng mã chưa quyết";
        public const string REVIEW_REASON_TOO_LONG_FORMAT = "Lý do không quá {0} ký tự";
        public const string REPORT_FIELD_SYMBOL = "Số, ký hiệu";
        public const string REPORT_FIELD_PLACE = "Địa danh";
        public const string REPORT_FIELD_APPROVER_PROPOSAL = "Đề xuất với người phê duyệt";
        public const string REPORT_FIELD_AGENCY_PROPOSAL = "Đề xuất với cơ quan nộp";
        public const string REPORT_FILE_NAME_FORMAT = "BaoCaoXuLyNghiepVu_{0}.docx";
        public const string AUDIT_RECEIVE_FORMAT = "Tiếp nhận đăng ký {0}";
        public const string AUDIT_SUBMIT_FOR_APPROVAL_FORMAT = "Trình phê duyệt đăng ký {0}";
        public const string AUDIT_REPORT_FORMAT = "Lưu báo cáo xử lý nghiệp vụ của đăng ký {0}";
        public const string AUDIT_DUPLICATE_DECIDE_FORMAT = "Quyết trùng hồ sơ {0} của đăng ký {1}: {2}";
        public const string AUDIT_HANDOVER_FORMAT = "Lưu biên bản thu nộp trực tiếp của đăng ký {0}";
    }
}
