namespace kho.be.shared.Constants.DigitalSignature
{
    public static class SignatureToolConst
    {
        public const string PDF_EXTENSION = ".pdf";
        public const string MESSAGE_NO_SIGNATURE = "File chưa có chữ ký số";
        public const string MESSAGE_UNREADABLE = "Không đọc được cấu trúc file PDF nên không kiểm được chữ ký";

        public const int DIAGNOSTIC_OK = 1;
        public const int DIAGNOSTIC_WARNING = 2;
        public const int DIAGNOSTIC_FAILED = 3;

        public const string DIAGNOSTIC_FONT = "font";
        public const string DIAGNOSTIC_TRUSTED_CAS = "trusted-cas";
        public const string DIAGNOSTIC_OCSP = "ocsp";
        public const string DIAGNOSTIC_TSA = "tsa";
        public const string DIAGNOSTIC_PLUGIN = "plugin";

        public const int DIAGNOSTIC_TSA_TIMEOUT_SECONDS = 20;
        public const int DIAGNOSTIC_OCSP_TIMEOUT_SECONDS = 20;
        public const int DIAGNOSTIC_TSA_PROBE_BYTES = 32;

        public const string NAME_FONT = "Font Times New Roman";
        public const string NAME_TRUSTED_CAS = "CA tin cậy đã ghim";
        public const string NAME_OCSP = "OCSP của CA";
        public const string NAME_TSA = "Máy chủ dấu thời gian (TSA)";
        public const string NAME_PLUGIN = "Phiên bản plugin được hỗ trợ";

        public const string MESSAGE_FONT_OK = "Có font Times New Roman, dựng được chữ ký TT05";
        public const string MESSAGE_FONT_MISSING = "Máy chủ thiếu font Times New Roman: mọi file ký có mặt chữ ký sẽ lỗi (xem Dockerfile, thư mục Fonts)";
        public const string MESSAGE_TRUSTED_CAS_OK = "Đã nạp {0} Root và {1} CA trung gian";
        public const string MESSAGE_TRUSTED_CAS_MISSING = "Chỉ nạp được {0}/{1} CA ghim (Root {2}, trung gian {3}): thiếu file hoặc sai mã SHA-256";
        public const string MESSAGE_TRUSTED_CAS_EMPTY = "Chưa nạp được Root hoặc CA trung gian nào: không có chứng thư nào ký được";
        public const string MESSAGE_OCSP_OK = "OCSP của CA trả lời, trạng thái chứng thư CA tốt";
        public const string MESSAGE_OCSP_FAILED = "Không hỏi được OCSP của CA: mở phiên ký sẽ bị chặn (mã 637)";
        public const string MESSAGE_OCSP_SKIPPED = "Chưa có CA trung gian để hỏi OCSP";
        public const string MESSAGE_TSA_OK = "TSA trả dấu thời gian sau {0} ms";
        public const string MESSAGE_TSA_FAILED = "Không xin được dấu thời gian từ TSA: file ký sẽ lỗi (mã 630)";
        public const string MESSAGE_PLUGIN = "Chỉ nhận plugin bản {0}";
    }
}
