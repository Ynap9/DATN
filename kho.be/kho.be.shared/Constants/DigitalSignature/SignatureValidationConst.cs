namespace kho.be.shared.Constants.DigitalSignature
{
    public static class SignatureValidationConst
    {
        public const int CONDITION_INTEGRITY = 1;
        public const int CONDITION_SIGNER = 2;
        public const int CONDITION_TIME = 3;
        public const int CONDITION_VALIDITY = 4;
        public const int CONDITION_CHAIN = 5;
        public static readonly IReadOnlyList<int> CONDITIONS = [CONDITION_INTEGRITY, CONDITION_SIGNER, CONDITION_TIME, CONDITION_VALIDITY, CONDITION_CHAIN];

        public const int STATUS_PASS = 1;
        public const int STATUS_FAIL = 2;
        public const int STATUS_UNKNOWN = 3;

        public const int CONCLUSION_VALID = 1;
        public const int CONCLUSION_UNKNOWN = 2;
        public const int CONCLUSION_INVALID = 3;

        public const string PADES_B_B = "B-B";
        public const string PADES_B_T = "B-T";
        public const string PADES_B_LT = "B-LT";
        public const string PADES_B_LTA = "B-LTA";

        public const string SUB_FILTER_DOCUMENT_TIMESTAMP = "ETSI.RFC3161";
        public const string OID_TIMESTAMP_TOKEN_ATTRIBUTE = "1.2.840.113549.1.9.16.2.14";
        public const string OID_SHA256 = "2.16.840.1.101.3.4.2.1";

        public const int SUB_FILTER_WINDOW_BYTES = 512;

        public const string MESSAGE_RANGE_INVALID = "ByteRange không hợp lệ hoặc vùng Contents không khớp";
        public const string MESSAGE_CMS_UNREADABLE = "Không đọc được khối chữ ký";
        public const string MESSAGE_DIGEST_MISMATCH = "Nội dung đã bị sửa sau khi ký (hash không khớp messageDigest)";
        public const string MESSAGE_INTACT = "Nội dung nguyên vẹn";
        public const string MESSAGE_APPENDED_KNOWN = "Phần nối sau chữ ký chỉ gồm dữ liệu kiểm tra dài hạn hoặc chữ ký tiếp theo";
        public const string MESSAGE_APPENDED_UNKNOWN = "Có thay đổi sau chữ ký không phân loại được, cần đối chiếu bằng công cụ khác";
        public const string MESSAGE_SIGNER_OK = "Chữ ký đúng khoá của chứng thư, signing-certificate-v2 khớp";
        public const string MESSAGE_SIGNER_MISSING_CERTIFICATE = "Khối chữ ký không kèm chứng thư người ký";
        public const string MESSAGE_SIGNATURE_BAD = "Chữ ký không khớp khoá công khai của chứng thư";
        public const string MESSAGE_SIGNING_CERTIFICATE_MISMATCH = "signing-certificate-v2 không khớp chứng thư người ký";
        public const string MESSAGE_KEY_USAGE = "Chứng thư không có quyền ký (digitalSignature hoặc nonRepudiation)";
        public const string MESSAGE_TIMESTAMP_MISSING = "Chưa có dấu thời gian nên không chứng minh được thời điểm ký";
        public const string MESSAGE_TIMESTAMP_UNREADABLE = "Không đọc được token dấu thời gian";
        public const string MESSAGE_TIMESTAMP_MISMATCH = "Token dấu thời gian không đóng lên chữ ký này hoặc chữ ký của TSA sai";
        public const string MESSAGE_TIMESTAMP_UNTRUSTED = "Chứng thư TSA không về Root đã ghim";
        public const string MESSAGE_TIMESTAMP_OK = "Dấu thời gian hợp lệ lúc {0:yyyy-MM-dd HH:mm:ss} UTC";
        public const string MESSAGE_ARCHIVE_TIMESTAMP_OK = "Chữ ký không có dấu thời gian riêng, có từ trước dấu thời gian lưu trữ lúc {0:yyyy-MM-dd HH:mm:ss} UTC";
        public const string MESSAGE_VALIDITY_NO_TIME = "Chưa có dấu thời gian nên không xác định được hiệu lực lúc ký";
        public const string MESSAGE_VALIDITY_UNTRUSTED_CHAIN = "Chuỗi chứng thư không về Root đã ghim nên không xác định được hiệu lực";
        public const string MESSAGE_VALIDITY_EXPIRED = "Chứng thư {0} ngoài thời hạn tại thời điểm ký";
        public const string MESSAGE_VALIDITY_REVOKED = "Chứng thư {0} đã bị thu hồi trước thời điểm ký";
        public const string MESSAGE_VALIDITY_OK_DSS = "Trạng thái chứng thư lúc ký đã có trong dữ liệu kiểm tra nhúng (DSS)";
        public const string MESSAGE_VALIDITY_OK_ONLINE = "Chứng thư còn hiệu lực theo OCSP lúc kiểm tra; file chưa nhúng bằng chứng lúc ký";
        public const string MESSAGE_VALIDITY_NO_EVIDENCE = "File chưa nhúng dữ liệu thu hồi (DSS) và chưa kiểm trực tuyến";
        public const string MESSAGE_VALIDITY_ONLINE_FAILED = "Không kiểm được trạng thái chứng thư trực tuyến";
        public const string MESSAGE_CHAIN_OK = "Chuỗi chứng thư về Root đã ghim";
        public const string MESSAGE_CHAIN_FAIL = "Chuỗi chứng thư không về Root đã ghim tại thời điểm ký";
        public const string WARNING_REVOKED_AFTER_SIGNING = "Chứng thư {0} bị thu hồi sau thời điểm ký";
    }
}
