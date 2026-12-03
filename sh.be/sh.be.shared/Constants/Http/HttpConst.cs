namespace sh.be.shared.Constants.Http
{
    public static class HttpConst
    {
        public const string CONTENT_TYPE_PDF = "application/pdf";
        public const string CONTENT_TYPE_JSON = "application/json";
        public const string CONTENT_TYPE_XML = "application/xml";
        public const string CONTENT_TYPE_OCTET_STREAM = "application/octet-stream";
        public static readonly IReadOnlyList<string> ACCEPTED_PDF_CONTENT_TYPES = [CONTENT_TYPE_PDF, CONTENT_TYPE_OCTET_STREAM];

        public const string CACHE_CONTROL_NO_STORE = "no-store";
        public const string CACHE_CONTROL_PRIVATE_FILE = "private, max-age=300";

        public const string FILE_DOWNLOAD_CONFIG_SECTION = "FileDownload";
        public const string FILE_DOWNLOAD_HTTP_CLIENT_NAME = "FileDownload";
    }
}
