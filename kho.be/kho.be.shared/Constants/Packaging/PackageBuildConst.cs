namespace kho.be.shared.Constants.Packaging
{
    public static class PackageBuildConst
    {
        public const string CONFIG_SECTION = "Packaging";

        public const string DONE = "done";
        public static readonly IReadOnlyList<string> BUILDABLE_STATUSES = [PackageSessionConst.PASSED, PackageSessionConst.WARNING, PackageSessionConst.FAILED];

        public const int FONDS_CODE_MAX_LENGTH = 50;
        public const string FONDS_CODE_PATTERN = "^[A-Za-z0-9_-]+$";
        public const int ARCHIVE_MAX_LENGTH = 100;
        public const int BUILD_ERROR_MAX_LENGTH = 1000;

        public const string BUILD_FAILED_MESSAGE = "Lỗi hệ thống khi dựng gói";
        public const string BUILD_PROGRESS_FORMAT = "Đã dựng {0}/{1} gói";
        public const string ALL_PACKAGES_FAILED_MESSAGE = "Không dựng được gói nào, xem lỗi từng gói";
        public const string BUILD_ERROR_PREFIX = "Dựng gói lỗi: ";
        public const string PACKAGE_ROW_MISSING_FORMAT = "File Excel không còn dòng {0} của gói";
        public const string PACKAGES_FOLDER = "packages";
        public const string ZIP_EXTENSION = ".zip";
        public const string ZIP_MIME_TYPE = "application/zip";
        public const int PACKAGE_LINK_HOURS = 1;
        public static readonly TimeSpan VIETNAM_OFFSET = TimeSpan.FromHours(7);

        public const string TITLE = "title";
        public const string CSIP_PROFILE = "https://earkcsip.dilcis.eu/profile/E-ARK-CSIP.xml";
        public const string METS_DECLARATION = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>";
        public const string EAD_DECLARATION = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"no\"?>";
        public const string PREMIS_DECLARATION = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>";
        public const string METS_NAMESPACE = "http://www.loc.gov/METS/";
        public const string XLINK_NAMESPACE = "http://www.w3.org/1999/xlink";
        public const string XSI_NAMESPACE = "http://www.w3.org/2001/XMLSchema-instance";
        public const string PREMIS_NAMESPACE = "http://www.loc.gov/premis/v3";
        public const string PREMIS_SCHEMA_LOCATION = "http://www.loc.gov/premis/v3 http://www.loc.gov/standards/premis/premis-3-0-draft.xsd";
        public const string PREMIS_IDENTIFIER_UUID = "UUID";
        public const string PREMIS_IDENTIFIER_LOCAL = "LOCAL";
        public const string PREMIS_CATEGORY_REPRESENTATION = "representation";
        public const string PREMIS_CATEGORY_FILE = "file";
        public const string PREMIS_ROLE_EXECUTING_PROGRAM = "executing program";
        public const string PREMIS_ROLE_IMPLEMENTER = "implementer";
        public const string PREMIS_AGENT_SOFTWARE = "Software";
        public const string PREMIS_AGENT_PERSON = "Person";
        public const string PREMIS_OUTCOME_SUCCESS = "success";
        public const string PREMIS_OUTCOME_FAILURE = "failure";
        public const string PREMIS_CONTENT_LOCATION_TYPE = "physical storage location";
        public const string PREMIS_CONTENT_LOCATION_FORMAT = "archival storage system with file name {0}";
        public const string PREMIS_STORAGE_MEDIUM = "hard disk";
        public const string PREMIS_EVENT_SEAL = "message digest calculation";
        public const string RECORD_STATUS_NEW = "NEW";
        public const string RECORD_STATUS_REPLACEMENT = "REPLACEMENT";
        public const string SEAL_FILE_CHANGED_FORMAT = "tệp {0} khác lúc niêm phong";
        public const string SEAL_FILE_MISSING_FORMAT = "thiếu {0} tệp đã niêm phong";
        public const string SEAL_NOT_FOUND_MESSAGE = "không đọc được niêm phong trong PREMIS";
        public const string PACKAGE_UNREADABLE_MESSAGE = "không mở được gói";
        public const string XML_DATE_FORMAT = "yyyy-MM-dd'T'HH:mm:ss.fffzzz";
        public const string CHECKSUM_TYPE = "SHA-256";
        public const string IDENTIFICATION_CODE = "IDENTIFICATIONCODE";
        public const string SCHEMAS_FOLDER = "schemas";
        public const string REPRESENTATIONS_FOLDER = "representations";
        public const string REPRESENTATION_NAME = "rep1";
        public const string DESCRIPTIVE_FOLDER = "metadata/descriptive";
        public const string PRESERVATION_FOLDER = "metadata/preservation";
        public const string DOCUMENTATION_FOLDER = "documentation";
        public const string DATA_FOLDER = "data";
        public const string METS_FILE_NAME = "METS.xml";
        public const string PREMIS_FILE_NAME = "PREMIS.xml";
        public const string REPRESENTATION_PREMIS_FILE_NAME_FORMAT = "PREMIS_{0}.xml";
        public const string REPRESENTATION_LABEL_FORMAT = "Representations/{0}";
        public const string METS_SCHEMA_FILE_NAME = "mets1_12.xsd";
        public const string TT05_METS_SCHEMA_FILE_NAME = "METS.xsd";
        public static readonly IReadOnlyList<string> COPIED_SCHEMA_FILE_NAMES = ["DILCISExtensionMETS.xsd", "DILCISExtensionSIPMETS.xsd", METS_SCHEMA_FILE_NAME, "xlink.xsd"];
        public static readonly IReadOnlyList<string> AIP_COPIED_SCHEMA_FILE_NAMES = [.. COPIED_SCHEMA_FILE_NAMES, "premis.xsd", TT05_METS_SCHEMA_FILE_NAME];
        // SIP theo gói mẫu nên không có METS.xsd; DIP không có gói mẫu nên theo cây thư mục TT05
        public static readonly IReadOnlyDictionary<int, IReadOnlyList<string>> PACKAGE_SCHEMA_FILE_NAMES = new Dictionary<int, IReadOnlyList<string>>
        {
            { PackageConst.AIP_HOSO, AIP_COPIED_SCHEMA_FILE_NAMES },
            { PackageConst.AIP_TAILIEU, AIP_COPIED_SCHEMA_FILE_NAMES },
            { PackageConst.SIP_HOSO, COPIED_SCHEMA_FILE_NAMES },
            { PackageConst.SIP_TAILIEU, COPIED_SCHEMA_FILE_NAMES },
            { PackageConst.DIP, [.. COPIED_SCHEMA_FILE_NAMES, TT05_METS_SCHEMA_FILE_NAME] },
        };

        public static readonly IReadOnlyList<int> AIP_PACKAGE_TYPES = [PackageConst.AIP_HOSO, PackageConst.AIP_TAILIEU];
        public static readonly IReadOnlyList<int> PRESERVATION_PACKAGE_TYPES = [PackageConst.AIP_HOSO, PackageConst.AIP_TAILIEU, PackageConst.DIP];

        public static readonly IReadOnlyDictionary<int, string> METS_TYPES = new Dictionary<int, string>
        {
            [PackageConst.AIP_HOSO] = "Mixed",
            [PackageConst.AIP_TAILIEU] = "Collection",
            [PackageConst.SIP_HOSO] = "Mixed",
            [PackageConst.SIP_TAILIEU] = "Collection",
            [PackageConst.DIP] = "MIXED",
        };

        public static readonly IReadOnlyDictionary<int, string> METS_PROFILES = new Dictionary<int, string>
        {
            [PackageConst.AIP_HOSO] = "http://www.ra.ee/METS/v01/IP.xml",
            [PackageConst.AIP_TAILIEU] = "http://www.ra.ee/METS/v01/IP.xml",
            [PackageConst.SIP_HOSO] = CSIP_PROFILE,
            [PackageConst.SIP_TAILIEU] = CSIP_PROFILE,
            [PackageConst.DIP] = "https://earkdip.dilcis.eu/profile/E-ARK-DIP.xml",
        };

        public static readonly IReadOnlyDictionary<int, string> OAIS_PACKAGE_TYPES = new Dictionary<int, string>
        {
            [PackageConst.AIP_HOSO] = "AIP",
            [PackageConst.AIP_TAILIEU] = "AIP",
            [PackageConst.SIP_HOSO] = "SIP",
            [PackageConst.SIP_TAILIEU] = "SIP",
            [PackageConst.DIP] = "DIP",
        };

        public static readonly IReadOnlyDictionary<int, string> REPRESENTATION_DIV_TYPES = new Dictionary<int, string>
        {
            [PackageConst.AIP_HOSO] = "NORMALIZED",
            [PackageConst.AIP_TAILIEU] = "NORMALIZED",
            [PackageConst.SIP_HOSO] = "ORIGINAL",
            [PackageConst.SIP_TAILIEU] = "ORIGINAL",
            [PackageConst.DIP] = "ORIGINAL",
        };

        public const int REGISTRATION_CODE_MAX_LENGTH = 100;
        public static readonly IReadOnlyList<int> SIP_PACKAGE_TYPES = [PackageConst.SIP_HOSO, PackageConst.SIP_TAILIEU];
        // Tên tệp ZIP: SIP theo số thứ tự hồ sơ trong lần nộp và mã gói, AIP theo loại gói và mã hồ sơ, DIP theo mã gói
        public const string SIP_FILE_NAME_FORMAT = "{0}_{1}.zip";
        public const string DIP_FILE_NAME_FORMAT = "{0}.zip";
        public static readonly IReadOnlyDictionary<int, string> AIP_FILE_NAME_FORMATS = new Dictionary<int, string>
        {
            [PackageConst.AIP_HOSO] = "AIP_ho-so_{0}.zip",
            [PackageConst.AIP_TAILIEU] = "AIP_tai-lieu_{0}.zip",
        };

        public static readonly IReadOnlyDictionary<int, string> PREMIS_EVENT_TYPES = new Dictionary<int, string>
        {
            [PackageConst.AIP_HOSO] = "transfer",
            [PackageConst.AIP_TAILIEU] = "transfer",
            [PackageConst.DIP] = "dissemination",
        };

        public static readonly IReadOnlyDictionary<int, string> PREMIS_OBJECT_IDENTIFIER_TYPES = new Dictionary<int, string>
        {
            [PackageSchemaConst.METADATA_TEXT] = "Doc",
            [PackageSchemaConst.METADATA_PICTURE] = "Pic",
            [PackageSchemaConst.METADATA_MEDIA] = "Media",
        };

        public static readonly IReadOnlyDictionary<int, IReadOnlyList<string>> SIP_HOSO_ELEMENT_ORDERS = new Dictionary<int, IReadOnlyList<string>>
        {
            [PackageSchemaConst.METADATA_PACKAGE] =
            [
                "confidenceLevel", "totalDoc", "endDate", "inforSign", "format", "fileCode", "description", "language", "paperFileCode",
                "riskRecoveryStatus", "title", "numberOfPage", "mode", "keyword", "numberOfPaper", "maintenance", "startDate", "riskRecovery",
            ],
            [PackageSchemaConst.METADATA_TEXT] =
            [
                "issuedDate", "confidenceLevel", "process", "docId", "subject", "inforSign", "typeName", "format", "docCode", "description",
                "language", "autograph", "riskRecoveryStatus", "codeNumber", "numberOfPage", "mode", "organName", "codeNotation", "keyword",
                "maintenance", "riskRecovery",
            ],
        };
    }
}
