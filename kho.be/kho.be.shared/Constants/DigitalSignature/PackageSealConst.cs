namespace kho.be.shared.Constants.DigitalSignature
{
    public static class PackageSealConst
    {
        public const int EVIDENCE_RECORD_VERSION = 1;
        // Chờ máy chủ dấu thời gian tối đa ngần này cho một gói, để đợt nạp nhiều hồ sơ không bị treo khi máy chủ lỗi
        public const int TIMEOUT_SECONDS = 30;
        // Loại bằng chứng ghi ở đầu niêm phong, lấy theo gói AIP thật
        public const string OID_EVIDENCE = "1.0.14533.4.0.1.3";
        public const string OID_SHA256 = "2.16.840.1.101.3.4.2.1";
        public const int TAG_DIGEST_ALGORITHM = 0;
        public const int TAG_ATTRIBUTES = 1;
        public const int TAG_REDUCED_HASHTREE = 2;
        public const string TIMESTAMP_UNREADABLE_MESSAGE = "Không đọc được giờ của dấu thời gian";
    }
}
