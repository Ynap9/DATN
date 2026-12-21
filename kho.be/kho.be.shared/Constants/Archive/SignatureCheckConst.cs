using kho.be.shared.Constants.DigitalSignature;

namespace kho.be.shared.Constants.Archive
{
    public static class SignatureCheckConst
    {
        // Trạng thái một dòng kết quả, số nhỏ là nặng hơn: một chữ ký nhận trạng thái nặng nhất thoả điều kiện
        public const int STATUS_REVOKED = 1;
        public const int STATUS_INVALID = 2;
        public const int STATUS_EXPIRED = 3;
        public const int STATUS_EXPIRING = 4;
        public const int STATUS_UNKNOWN = 5;
        public const int STATUS_VALID = 6;
        public const int STATUS_NO_SIGNATURE = 7;
        public const int STATUS_ERROR = 8;
        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_REVOKED] = "Bị thu hồi",
            [STATUS_INVALID] = "Không hợp lệ",
            [STATUS_EXPIRED] = "Hết hạn bảo vệ",
            [STATUS_EXPIRING] = "Sắp hết hạn bảo vệ",
            [STATUS_UNKNOWN] = "Không xác định",
            [STATUS_VALID] = "Hợp lệ",
            [STATUS_NO_SIGNATURE] = "Không có chữ ký",
            [STATUS_ERROR] = "Lỗi đọc tệp",
        };
        // Trạng thái vào thông báo cảnh báo cuối lượt (Không xác định chỉ hiện ở số liệu, không báo)
        public static readonly IReadOnlyList<int> WARNING_STATUSES = [STATUS_REVOKED, STATUS_INVALID, STATUS_EXPIRED, STATUS_EXPIRING];

        // Lý do của dòng ArchiveDocumentVersion (SystemSigningConst.VERSION_REASON_*)
        public static readonly IReadOnlyDictionary<int, string> VERSION_REASON_NAMES = new Dictionary<int, string>
        {
            [SystemSigningConst.VERSION_REASON_SIGN] = "Ký số",
            [SystemSigningConst.VERSION_REASON_RESIGN] = "Ký lại",
            [SystemSigningConst.VERSION_REASON_ARCHIVE_TIMESTAMP] = "Gia hạn dấu thời gian",
        };
        public const string VERSION_REASON_IMPORT_NAME = "Nạp gói";

        public const string REF_TYPE_CHECK = "SignatureCheck";
        public const string REF_ID_ALL = "all";
        public const string EXCLUSIVE_KEY = "SIGNATURE_CHECK";
        public const string TIMESTAMP_EXCLUSIVE_KEY = "ARCHIVE_TIMESTAMP";
        public const string RECURRING_JOB_ID = "signature-check";

        public const int SIGNER_MAX_LENGTH = 500;
        public const int SERIAL_MAX_LENGTH = 200;
        public const int ISSUER_MAX_LENGTH = 1000;
        public const int MESSAGE_MAX_LENGTH = 2000;
        public const int SIGNED_FOLDER_MAX_LENGTH = 200;
        public const int TIMESTAMP_MAX_DOCUMENTS = 200;

        public const string PROGRESS_FORMAT = "Đã kiểm {0}/{1} văn bản";
        public const string MESSAGE_JOINER = "; ";
        public const string MESSAGE_NO_SIGNATURE = "Văn bản chưa có chữ ký số";
        public const string MESSAGE_EXPIRING_FORMAT = "Hết hạn bảo vệ ngày {0:dd/MM/yyyy}, còn {1} ngày: gia hạn dấu thời gian lưu trữ";
        public const string MESSAGE_EXPIRED_FORMAT = "Đã hết hạn bảo vệ ngày {0:dd/MM/yyyy}: gia hạn dấu thời gian lưu trữ ngay để giữ bằng chứng";
        public const string MESSAGE_READ_ERROR_FORMAT = "Không đọc được tệp: {0}";
        // Khớp phần đầu của câu "thu hồi" mà bộ kiểm chữ ký sinh ra (thu hồi trước lúc ký: điều kiện hiệu lực FAIL; sau lúc ký: cảnh báo)
        public const string REVOKED_MARKER = "thu hồi";

        public const string NOTIFY_SUBJECT_FORMAT = "Lượt kiểm chữ ký số #{0}";
        public const string NOTIFY_COUNT_FORMAT = "{0}: {1}";
        public const string NOTIFY_BODY_FORMAT = "{0} có chữ ký cần xử lý: {1}";
        public const int ERROR_LIST_LIMIT = 5;
        public const string LIST_JOINER = ", ";
        public const string DOCUMENT_BATCH_FORMAT = "{0} (lô #{1})";
        public const string IN_OPEN_BATCH_FORMAT = "{1} văn bản đang ở lô ký chưa xong: {0}. Ký xong, hủy hoặc xóa lô đó trước";
        public const string AUDIT_START_FORMAT = "Kiểm chữ ký số ngay, tác vụ #{0}";
        public const string AUDIT_TIMESTAMP_FORMAT = "Gia hạn dấu thời gian lưu trữ, tác vụ #{0}, {1} văn bản";
        public const string PROGRESS_TIMESTAMP_FORMAT = "Đã gia hạn {0}/{1} văn bản, lỗi {2}";
        public const string EVENT_TIMESTAMP_FORMAT = "Gia hạn dấu thời gian lưu trữ (PAdES B-LTA), tác vụ #{0}";
        public const string TIMESTAMP_ERROR_FORMAT = "Văn bản #{0}: {1}";
        public const string TIMESTAMP_ERROR_MESSAGE = "Lỗi khi đóng dấu thời gian, chạy lại để gia hạn tiếp";
    }
}
