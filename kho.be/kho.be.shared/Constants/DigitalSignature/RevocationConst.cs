namespace kho.be.shared.Constants.DigitalSignature
{
    public static class RevocationConst
    {
        public const string HTTP_CLIENT_NAME = "Revocation";
        public const int TIMEOUT_SECONDS = 30;
        public const int MAX_ATTEMPTS = 2;
        public const string OCSP_REQUEST_CONTENT_TYPE = "application/ocsp-request";
        public const int NONCE_BYTES = 16;

        public const int DEFAULT_CLOCK_SKEW_MINUTES = 5;
        public const int DEFAULT_FUTURE_TOLERANCE_MINUTES = 15;
        public const int REFRESH_BEFORE_MINUTES = 10;
        public const int MIN_RSA_KEY_BITS = 3072;
        public const int CRL_MAX_BYTES = 1024 * 1024;

        public const string OID_OCSP_SIGNING = "1.3.6.1.5.5.7.3.9";
        public const string OID_CERTIFICATE_POLICIES = "2.5.29.32";

        public const int RESULT_GOOD = 1;
        public const int RESULT_REVOKED = 2;
        public const int RESULT_UNKNOWN = 3;

        public static readonly IReadOnlyList<string> DEFAULT_ALLOWED_HOSTS = ["ocsp.ca.gov.vn", "ca.gov.vn"];
        public static readonly IReadOnlyList<string> DEFAULT_ALLOWED_POLICIES = ["2.16.704.1.1.1.1.1"];

        public const string KEY_USAGE_MESSAGE = "Chứng thư số không được cấp quyền ký (thiếu digitalSignature hoặc nonRepudiation)";
        public const string WEAK_KEY_WARNING = "Chứng thư {0} dùng khoá RSA {1} bit, QCVN 16:2025 yêu cầu từ {2} bit";
        public const string POLICY_WARNING = "Chứng thư {0} không thuộc policy cho phép ({1})";
    }
}
