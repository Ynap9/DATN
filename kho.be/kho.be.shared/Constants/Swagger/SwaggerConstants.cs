namespace kho.be.shared.Constants.Swagger
{
    public static class SwaggerConstants
    {
        public const string TITLE_FORMAT = "Kho API {0} - {1}";
        public const string ALL = "all";
        public const string AUTH = "auth";
        public const string CORE = "core";
        public const string DIGITAL_SIGNATURE = "digitalsignature";
        public const string PACKAGING = "packaging";
        public const string CATEGORY = "category";
        public const string ARCHIVE = "archive";
        public const string USAGE = "usage";
        public const string SUBMISSION = "submission";
        public const string DISPOSAL = "disposal";
        public const string COMMON = "common";
        public const string DOCUMENT_NAME_FORMAT = "{0}-{1}";
        public const string DEPRECATED_DESCRIPTION = "Phiên bản này đã ngừng phát triển, hãy chuyển sang phiên bản mới hơn.";
        public const string SUNSET_DESCRIPTION = "Ngừng hoạt động từ ngày {0:dd/MM/yyyy}.";

        public static readonly string[] MODULES = [AUTH, CORE, DIGITAL_SIGNATURE, PACKAGING, CATEGORY, ARCHIVE, USAGE, SUBMISSION, DISPOSAL];
        public static readonly string[] DOCUMENTS = [ALL, .. MODULES];
    }
}
