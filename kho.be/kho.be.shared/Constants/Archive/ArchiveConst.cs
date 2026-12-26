using kho.be.shared.Constants.Packaging;

namespace kho.be.shared.Constants.Archive
{
    public static class ArchiveConst
    {
        public const string CONFIG_SECTION = "Archive";

        public const int STATUS_ACTIVE = 1;
        public const int STATUS_PENDING_DUPLICATE = 2;
        public const int STATUS_DISPOSAL_REVIEW = 3;
        public const int STATUS_REJECTED = 4;
        // Hồ sơ thu nộp đã qua kiểm gói, chờ xử lý nghiệp vụ và phê duyệt; chưa vào kho
        public const int STATUS_PENDING_APPROVAL = 5;
        // Đã thực hiện huỷ theo quyết định (TT05 Đ50.3): giữ dòng đặc tả để lưu vết, tệp và gói đã xoá
        public const int STATUS_DESTROYED = 6;

        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_ACTIVE] = "Đang lưu",
            [STATUS_PENDING_DUPLICATE] = "Chờ xử lý trùng",
            [STATUS_DISPOSAL_REVIEW] = "Xem xét hủy",
            [STATUS_REJECTED] = "Không tiếp nhận",
            [STATUS_PENDING_APPROVAL] = "Chờ duyệt",
            [STATUS_DESTROYED] = "Đã hủy",
        };

        // Một dòng ArchiveDossier là hồ sơ (SIP_hoso) hoặc gói tài liệu (SIP_tailieu)
        public const int KIND_DOSSIER = 1;
        public const int KIND_PACKAGE = 2;

        public static readonly IReadOnlyDictionary<int, string> KIND_NAMES = new Dictionary<int, string>
        {
            [KIND_DOSSIER] = "Hồ sơ",
            [KIND_PACKAGE] = "Gói tài liệu",
        };

        // Đặc tả hiện hành của hồ sơ giữ theo bộ trường của gói nộp
        public static readonly IReadOnlyDictionary<int, int> KIND_SIP_PACKAGE_TYPES = new Dictionary<int, int>
        {
            [KIND_DOSSIER] = PackageConst.SIP_HOSO,
            [KIND_PACKAGE] = PackageConst.SIP_TAILIEU,
        };

        public static readonly IReadOnlyDictionary<int, int> KIND_AIP_PACKAGE_TYPES = new Dictionary<int, int>
        {
            [KIND_DOSSIER] = PackageConst.AIP_HOSO,
            [KIND_PACKAGE] = PackageConst.AIP_TAILIEU,
        };
        public const int SOURCE_MAX_LENGTH = 1;

        // Ba cách quyết hồ sơ trùng mã (TT05 Đ24.1b, CV 903/VTLTNN-QLII mục 3d)
        public const int DUPLICATE_DECISION_REJECT = 1;
        public const int DUPLICATE_DECISION_REPLACE = 2;
        public const int DUPLICATE_DECISION_SUFFIX = 3;

        public static readonly IReadOnlyDictionary<int, string> DUPLICATE_DECISION_NAMES = new Dictionary<int, string>
        {
            [DUPLICATE_DECISION_REJECT] = "Không tiếp nhận",
            [DUPLICATE_DECISION_REPLACE] = "Tiếp nhận thay thế",
            [DUPLICATE_DECISION_SUFFIX] = "Tiếp nhận thêm phụ tố",
        };

        // Kết quả so tệp hai hồ sơ trùng mã theo SHA-256 của từng cặp văn bản cùng số thứ tự
        public const int COMPARE_RESULT_IDENTICAL = 1;
        public const int COMPARE_RESULT_PARTIAL = 2;
        public const int COMPARE_RESULT_DIFFERENT = 3;

        public static readonly IReadOnlyDictionary<int, string> COMPARE_RESULT_NAMES = new Dictionary<int, string>
        {
            [COMPARE_RESULT_IDENTICAL] = "Giống hết",
            [COMPARE_RESULT_PARTIAL] = "Giống một phần",
            [COMPARE_RESULT_DIFFERENT] = "Khác hẳn",
        };

        // RECORDSTATUS của metsHdr (TT05 Phụ lục I), không có thẻ thì là NEW
        public const string RECORD_STATUS_NEW = PackageBuildConst.RECORD_STATUS_NEW;
        public const string RECORD_STATUS_SUPPLEMENT = "SUPPLEMENT";
        public const string RECORD_STATUS_REPLACEMENT = PackageBuildConst.RECORD_STATUS_REPLACEMENT;
        public const int RECORD_STATUS_MAX_LENGTH = 20;

        public static readonly IReadOnlyDictionary<string, string> RECORD_STATUS_NAMES = new Dictionary<string, string>
        {
            [RECORD_STATUS_NEW] = "Tạo mới",
            [RECORD_STATUS_SUPPLEMENT] = "Bổ sung",
            [RECORD_STATUS_REPLACEMENT] = "Thay thế",
            ["TEST"] = "Kiểm tra",
            ["OTHER"] = "Khác",
        };

        // Mã hồ sơ thêm phụ tố: <mã cũ>.<n>
        public const string SUFFIX_FILE_CODE_FORMAT = "{0}.{1}";

        // Năm hết hạn = năm kết thúc + số năm của mã thời hạn; 01 Vĩnh viễn và 07 Khác không có năm hết hạn
        public static readonly IReadOnlyDictionary<string, int> MAINTENANCE_YEARS = new Dictionary<string, int>
        {
            ["02"] = 70,
            ["03"] = 50,
            ["04"] = 30,
            ["05"] = 20,
            ["06"] = 10,
        };

        // Nguồn nộp và sưu tầm chỉ nhận thời hạn vĩnh viễn (TT05 Phụ lục III)
        public const string IMPORT_MAINTENANCE = "01";

        public const long MAX_UPLOAD_BYTES = PackageSessionConst.MAX_UPLOAD_BYTES;
        public const string ZIP_EXTENSION = ".zip";
        public const string PDF_EXTENSION = ".pdf";
        public const string PDF_MIME_TYPE = "application/pdf";
        public const string XML_EXTENSION = ".xml";

        // Cấu trúc gói SIP_hoso (TT05 Phụ lục I)
        public const string CSIP_NAMESPACE = "https://DILCIS.eu/XML/METS/CSIPExtensionMETS";
        public const string EAD_FILE_NAME = "EAD.xml";
        public const string EAD_DOC_PREFIX = "EAD_DOC_";
        // Đặc tả phim, ảnh và ghi âm, ghi hình: chưa nhận
        public static readonly IReadOnlyList<string> UNSUPPORTED_DOC_PREFIXES = ["EAD_PIC_", "EAD_MEDIA_"];
        public const string HOLEY_FILE_GROUP_USE = "Holeyfile";
        public const string FETCH_FILE_SUFFIX = ".fetch.txt";
        // Thẻ AIP kho tự sinh khi dựng (mã hồ sơ, mã hồ sơ + số thứ tự văn bản)
        public static readonly IReadOnlyList<string> AIP_GENERATED_ELEMENTS = [PackageSessionConst.ARC_FILE_CODE, PackageSessionConst.ARC_DOC_CODE];

        // Tệp theo lần nộp vì PDF tải lên trước khi có Id hồ sơ; AIP mỗi lần dựng một tệp mới, chỉ giữ tệp đầu tiên và tệp mới nhất
        public const string ACCESSION_PREFIX_FORMAT = "archive/accession/{0}/";
        public const string ACCESSION_ZIP_KEY_FORMAT = "archive/accession/{0}/zip/{1}";
        public const string ACCESSION_FILES_PREFIX_FORMAT = "archive/accession/{0}/files/";
        public const string ACCESSION_DOSSIER_FILES_PREFIX_FORMAT = "archive/accession/{0}/files/{1}/";
        public const string DOCUMENT_FILE_KEY_FORMAT = "archive/accession/{0}/files/{1}/{2}.pdf";
        public const string AIP_KEY_FORMAT = "archive/aip/{0}/{1}.zip";
        public const string AIP_PREFIX_FORMAT = "archive/aip/{0}/";
        public const string AIP_TIME_FORMAT = "yyyyMMddHHmmss";
        public const int FILE_URL_LIFETIME_MINUTES = 10;

        public const string IMPORT_EXCLUSIVE_KEY = "ARCHIVE_IMPORT";
        public const string AIP_EXCLUSIVE_KEY_FORMAT = "ARCHIVE_AIP_{0}";
        public const string REF_TYPE_ACCESSION = "Accession";
        public const string REF_TYPE_DOSSIER = "Dossier";

        public const int FILE_NAME_MAX_LENGTH = 260;
        public const int OBJECT_KEY_MAX_LENGTH = 500;
        public const int DOC_ID_MAX_LENGTH = 25;
        public const int SHA256_LENGTH = 64;
        public const int WARNING_MAX_LENGTH = 500;
        public const int DECISION_NOTE_MAX_LENGTH = 1000;
        public const int AIP_OBJID_MAX_LENGTH = 100;
        public const int VALUE_MAX_LENGTH = 4000;
        // Khoá index SQL Server tối đa 1700 byte nên chỉ index 450 ký tự đầu của giá trị
        public const int SHORT_VALUE_MAX_LENGTH = 450;

        // Độ dài cột hồ sơ theo trường SIP_hoso / METADATA_PACKAGE của cấu hình đóng gói
        public const int FILE_CODE_MAX_LENGTH = 100;
        public const int TITLE_MAX_LENGTH = 1000;
        public const int MAINTENANCE_MAX_LENGTH = 100;
        public const int MODE_MAX_LENGTH = 30;
        public const int LANGUAGE_MAX_LENGTH = 100;
        public const int KEYWORD_MAX_LENGTH = 100;
        public const int FORMAT_MAX_LENGTH = 50;
        public const int INFOR_SIGN_MAX_LENGTH = 30;
        public const int CONFIDENCE_LEVEL_MAX_LENGTH = 40;
        public const int PAPER_FILE_CODE_MAX_LENGTH = 100;
        public const int RISK_RECOVERY_STATUS_MAX_LENGTH = 2;
        public const int DESCRIPTION_MAX_LENGTH = 2000;

        // Thẻ EAD dùng ở kho (docId, docCode, arcFileCode, docOrdinal dùng hằng của PackageSessionConst)
        public const string ELEMENT_FILE_CODE = "fileCode";
        public const string ELEMENT_DOC_ID = "docId";
        public const string ELEMENT_TITLE = "title";
        public const string ELEMENT_MAINTENANCE = "maintenance";
        public const string ELEMENT_MODE = "mode";
        public const string ELEMENT_SOURCE = "source";
        // Chế độ sử dụng 03 Mật: phải giải mật trước khi nộp / nạp
        public const string MODE_SECRET = "03";
        public const string ELEMENT_LANGUAGE = "language";
        public const string ELEMENT_START_DATE = "startDate";
        public const string ELEMENT_END_DATE = "endDate";
        public const string ELEMENT_KEYWORD = "keyword";
        public const string ELEMENT_TOTAL_DOC = "totalDoc";
        public const string ELEMENT_NUMBER_OF_PAPER = "numberOfPaper";
        public const string ELEMENT_NUMBER_OF_PAGE = "numberOfPage";
        public const string ELEMENT_FORMAT = "format";
        public const string ELEMENT_INFOR_SIGN = "inforSign";
        public const string ELEMENT_CONFIDENCE_LEVEL = "confidenceLevel";
        public const string ELEMENT_PAPER_FILE_CODE = "paperFileCode";
        public const string ELEMENT_RISK_RECOVERY = "riskRecovery";
        public const string ELEMENT_RISK_RECOVERY_STATUS = "riskRecoveryStatus";
        public const string ELEMENT_DESCRIPTION = "description";
        public const string ELEMENT_TYPE_NAME = "typeName";
        public const string ELEMENT_CODE_NUMBER = "codeNumber";
        public const string ELEMENT_CODE_NOTATION = "codeNotation";
        public const string ELEMENT_ISSUED_DATE = "issuedDate";
        public const string ELEMENT_ORGAN_NAME = "organName";
        public const string ELEMENT_SUBJECT = "subject";

        // 6 cột cố định của bảng văn bản khi chưa chọn loại; codeNumber hiện ghép "số / ký hiệu"
        public static readonly IReadOnlyList<string> DEFAULT_DOCUMENT_COLUMNS = [ELEMENT_DOC_ID, ELEMENT_CODE_NUMBER, ELEMENT_ISSUED_DATE, ELEMENT_SUBJECT, ELEMENT_ORGAN_NAME, ELEMENT_TYPE_NAME];
        public const string CODE_NUMBER_NOTATION_FORMAT = "{0}/{1}";
        public const string CODE_NUMBER_NOTATION_LABEL = "Số, ký hiệu";
        public const char CODE_NUMBER_NOTATION_SEPARATOR = '/';
        // Trường cho nhiều giá trị lưu các mã cách nhau dấu phẩy
        public const string MULTIPLE_VALUE_SEPARATOR = ",";
        public const string CODE_NAME_FORMAT = "{0} · {1}";

        public const string OPERATOR_CONTAINS = "CONTAINS";
        public const string OPERATOR_EQUALS = "EQUALS";
        public const string OPERATOR_BETWEEN = "BETWEEN";
        public const string DATE_VALUE_FORMAT = "dd/MM/yyyy";
        public const string BOOLEAN_TRUE = "1";
        public const string BOOLEAN_FALSE = "0";

        // Câu ghi vào sự kiện PREMIS / cảnh báo
        public const string EVENT_RECEIVED_FORMAT = "Tiếp nhận SIP {0}";
        public const string EVENT_FIXITY_FORMAT = "{0} / {1} tệp khớp SHA-256";
        public const string EVENT_AIP_BUILT_FORMAT = "Dựng AIP {0}";
        public const string EVENT_AIP_UPDATED = "Cập nhật AIP";
        public const string EVENT_AIP_SEALED_FORMAT = "Niêm phong gói {0} bằng dấu thời gian";
        public const string EVENT_DECISION_FORMAT = "Lý do: {0}";
        public const string AUDIT_IMPORT_FORMAT = "{0}: {1} gói";
        public const string REASON_TOO_LONG_FORMAT = "Lý do tối đa {0} ký tự";
        public const string EVENT_DISPOSAL_FORMAT = "Trùng lặp với hồ sơ {0} được tiếp nhận. Lý do: {1}";
        public const string EVENT_SUFFIX_FORMAT = "Tiếp nhận thêm phụ tố: {0} → {1}, mã {2} văn bản đổi {0}.<số thứ tự> → {1}.<số thứ tự>. Lý do: {3}";
        public const string AIP_MISSING_FIELDS_FORMAT = "Chưa dựng được gói AIP: thiếu {0}";
        public const string AIP_ARCHIVE_CODE_MISSING = "Chưa cấu hình mã cơ quan lưu trữ (Archive:Code) để dựng gói AIP";
        public const string AIP_FAILED_MESSAGE = "Dựng gói AIP lỗi do sự cố hệ thống";

        public const string AIP_MISSING_FIELD_FORMAT = "{0} ({1})";
        public const string AIP_MISSING_DOCUMENT_FIELD_FORMAT = "{0} ({1}) của văn bản {2}";
        public const string AUDIT_DECIDE_FORMAT = "{0}: {1}";
    }
}
