using kho.be.shared.Constants.DigitalSignature;

namespace kho.be.shared.Constants.Usage
{
    // Bản cấp cho độc giả từ dòng phiếu đã duyệt (TT05 Đ37, 40–43)
    public static class UsageCopyConst
    {
        public const int KIND_READING = 1;
        public const int KIND_COPY = 2;
        public const int KIND_CERTIFIED = 3;
        public const int KIND_DIP = 4;
        public const int KIND_PAPER = 5;
        // Kết quả cung cấp thông tin của cả phiếu, không gắn dòng / hồ sơ
        public const int KIND_INFO_RESULT = 6;

        public static readonly IReadOnlyDictionary<int, string> KIND_NAMES = new Dictionary<int, string>
        {
            [KIND_READING] = "Bản đọc",
            [KIND_COPY] = "Bản sao",
            [KIND_CERTIFIED] = "Bản sao có xác thực",
            [KIND_DIP] = "Gói DIP",
            [KIND_PAPER] = "Bản giấy",
            [KIND_INFO_RESULT] = "Kết quả cung cấp thông tin",
        };

        public const int STATUS_CREATING = 1;
        public const int STATUS_WAITING_SIGN = 2;
        public const int STATUS_READY = 3;
        public const int STATUS_EXPIRED = 4;
        public const int STATUS_PURGED = 5;
        public const int STATUS_FAILED = 6;
        // DIP: tệp xác thực đã ký, chờ viên chức bấm đóng gói
        public const int STATUS_WAITING_PACKAGE = 7;

        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_CREATING] = "Đang tạo",
            [STATUS_WAITING_SIGN] = "Chờ ký",
            [STATUS_READY] = "Sẵn sàng",
            [STATUS_EXPIRED] = "Hết hạn",
            [STATUS_PURGED] = "Đã xoá",
            [STATUS_FAILED] = "Lỗi",
            [STATUS_WAITING_PACKAGE] = "Chờ đóng gói",
        };

        // Bản cấp còn giữ chỗ của dòng phiếu: lỗi thì cấp lại được
        public static readonly IReadOnlyList<int> ACTIVE_STATUSES = [STATUS_CREATING, STATUS_WAITING_SIGN, STATUS_READY, STATUS_EXPIRED, STATUS_PURGED, STATUS_WAITING_PACKAGE];
        public static readonly IReadOnlyList<int> DOWNLOAD_KINDS = [KIND_COPY, KIND_CERTIFIED, KIND_DIP, KIND_INFO_RESULT];

        public const int AUTH_NO_MAX_LENGTH = 20;
        public const int ERROR_TEXT_MAX_LENGTH = 2000;
        public const int NOTE_MAX_LENGTH = 1000;
        public const int OBJECT_KEY_MAX_LENGTH = 500;

        public const string AUTH_NO_PREFIX_FORMAT = "XT-{0}-";
        public const string AUTH_NO_FORMAT = "XT-{0}-{1:0000}";
        public const string AUTH_NO_LOCK_SQL = "EXEC sp_getapplock @Resource = N'sudung.UsageCopy.AuthNo', @LockMode = 'Exclusive', @LockOwner = 'Transaction'";

        public const string COPY_OBJECT_KEY_FORMAT = "usage/copy/{0}.pdf";
        public const string AUTH_OBJECT_KEY_FORMAT = "usage/copy/{0}-auth.pdf";
        public const string SIGNED_OBJECT_KEY_FORMAT = "usage/copy/{0}-signed.pdf";
        public const string PACKAGE_OBJECT_KEY_FORMAT = "usage/copy/{0}.zip";
        public const string PDF_CONTENT_TYPE = "application/pdf";
        public const string ZIP_CONTENT_TYPE = "application/zip";
        public const string COPY_FILE_NAME_FORMAT = "BanSao_{0}.pdf";
        public const string CERTIFIED_FILE_NAME_FORMAT = "BanSaoXacThuc_{0}.pdf";
        public const string DIP_FILE_NAME_FORMAT = "DIP_{0}.zip";
        public const string INFO_RESULT_FILE_NAME_FORMAT = "KetQua_{0}.pdf";
        public const string SIGNING_FOLDER_FORMAT = "Bản sao phiếu {0}";
        public const string ATTACHMENT_DISPOSITION_FORMAT = "attachment; filename=\"{0}\"";

        // Chữ "BẢN SAO" Đ40.4: góc trên bên phải trang đầu, Times New Roman, in thường, đứng, cỡ 10, màu đen
        public const string COPY_MARK_TEXT = "BẢN SAO";
        public const double COPY_MARK_FONT_SIZE = 10;
        // Dưới khối chữ ký TT05 của bản gốc để không đè lên dòng thời gian ký
        public const double COPY_MARK_TOP = TemplateConst.COPY_SIGNATURE_TOP;
        public const double COPY_MARK_MARGIN = 10;

        // Tệp văn bản xác thực DIP (Đ42.2)
        public const string AUTH_TITLE = "VĂN BẢN XÁC THỰC TÀI LIỆU LƯU TRỮ SỐ";
        public const string AUTH_COPIES = "01";
        public const string AUTH_DATE_FORMAT = "dd/MM/yyyy";
        public const string LABEL_AUTH_NO = "Mã xác thực lưu trữ";
        public const string LABEL_ARCHIVE_NAME = "Tên lưu trữ lịch sử";
        public const string LABEL_RECEIVER = "Người nhận (họ và tên, số định danh)";
        public const string LABEL_ARC_DOC_CODE = "Mã lưu trữ của tài liệu gốc";
        public const string LABEL_CODE = "Số và ký hiệu của tài liệu gốc";
        public const string LABEL_TYPE_NAME = "Tên loại tài liệu";
        public const string LABEL_SUBJECT = "Trích yếu nội dung hoặc tiêu đề";
        public const string LABEL_PURPOSE = "Mục đích sử dụng";
        public const string LABEL_ISSUED_DATE = "Ngày cấp";
        public const string LABEL_VALID_UNTIL = "Thời hạn sử dụng";
        public const string LABEL_COPIES = "Số lượng bản";
        public const string RECEIVER_FORMAT = "{0}, {1}";
        public const string CODE_FORMAT = "{0}/{1}";
        public const string VALID_UNTIL_FORMAT = "Đến hết ngày {0}";
        // Mã mục đích / đối tượng của EAD cấp gói DIP (Phụ lục V); không tính phí nên đối tượng là Khác
        public const string DIP_PURPOSE_PERSONAL = "01";
        public const string DIP_PURPOSE_OFFICIAL = "02";
        public const string DIP_FEE_OBJECT_OTHER = "10";
        public const string DIP_DATE_FORMAT = "dd/MM/yyyy";
        public const string DIP_REQUEST_DATE_ELEMENT = "requestDate";
        public const string DIP_PURPOSE_ELEMENT = "purpose";
        public const string DIP_PURPOSE_CONTENT_ELEMENT = "purposeContent";
        public const string DIP_FEE_OBJECT_ELEMENT = "feeObjectType";
        public const string DIP_RESEARCH_TOPIC_ELEMENT = "researchTopic";
        public const string DIP_DESCRIPTION_ELEMENT = "description";

        // Thư báo bản sao cho độc giả nhận qua thư điện tử: chỉ gửi link trang Phiếu của tôi, phải đăng nhập mới tải
        public const string MY_REQUEST_PATH_FORMAT = "{0}/kho/usage/my-request/{1}";
        public const string MAIL_SUBJECT_FORMAT = "Bản cấp tài liệu lưu trữ theo phiếu {0}";
        public const string MAIL_BODY_FORMAT = "<p>Bản cấp theo phiếu {0} đã sẵn sàng. Đăng nhập và tải tại: <a href=\"{1}\">{1}</a>.</p><p>Hạn tải: hết ngày {2}.</p>";

        public const string ISSUE_PROGRESS_FORMAT = "Đã tạo {0}/{1} bản";
        public const string BUILD_FAILED_MESSAGE = "Không tạo được bản cấp";
        public const string DOSSIER_NOT_SERVED_MESSAGE = "Hồ sơ không còn ở trạng thái Đang lưu";
        public const string ARCHIVE_INFO_MISSING_LOG = "Thiếu Archive:Name / Archive:Code, không tạo bản cấp";

        public const string ACTION_ISSUE = "Cấp bản sao";
        public const string AUDIT_ISSUE_FORMAT = "Cấp {0} cho {1} dòng phiếu {2}";
        public const string AUDIT_SIGNING_FORMAT = "Trình ký xác thực {0} bản, lô ký {1}";
        public const string AUDIT_PAPER_FORMAT = "Ghi đã cấp bản giấy {0} dòng phiếu {1}";

        public const string PURGE_RECURRING_JOB_ID = "usage-copy-purge";
    }
}
