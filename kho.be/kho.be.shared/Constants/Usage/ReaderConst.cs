namespace kho.be.shared.Constants.Usage
{
    // Đối tượng độc giả theo NĐ 113 Đ19, hai trục riêng; khoanh vùng null = cả hai giá trị của trục
    public static class ReaderConst
    {
        public const int NATIONALITY_DOMESTIC = 1;
        public const int NATIONALITY_FOREIGN = 2;
        public const int ORGANIZATION_INTERNAL = 1;
        public const int ORGANIZATION_EXTERNAL = 2;

        public static readonly IReadOnlyDictionary<int, string> NATIONALITY_NAMES = new Dictionary<int, string>
        {
            [NATIONALITY_DOMESTIC] = "Trong nước",
            [NATIONALITY_FOREIGN] = "Nước ngoài",
        };

        public static readonly IReadOnlyDictionary<int, string> ORGANIZATION_NAMES = new Dictionary<int, string>
        {
            [ORGANIZATION_INTERNAL] = "Nội bộ",
            [ORGANIZATION_EXTERNAL] = "Bên ngoài",
        };

        public const string SCOPE_ALL_NAME = "Cả hai";

        // Đăng ký độc giả (TT05 Đ35.2): Chờ duyệt → Đã duyệt (có tài khoản) hoặc Từ chối; từ chối rồi thì đăng ký lại bằng đơn mới
        public const int STATUS_PENDING = 1;
        public const int STATUS_APPROVED = 2;
        public const int STATUS_REJECTED = 3;

        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_PENDING] = "Chờ duyệt",
            [STATUS_APPROVED] = "Đã duyệt",
            [STATUS_REJECTED] = "Từ chối",
        };

        // Đơn còn hiệu lực giữ số định danh và email, đơn mới trùng thì bị chặn
        public static readonly int[] ACTIVE_STATUSES = [STATUS_PENDING, STATUS_APPROVED];
        public static readonly int[] EDITABLE_STATUSES = [STATUS_PENDING, STATUS_APPROVED];

        public const string REF_TYPE_READER = "Reader";
        public const string VIETNAM_NAME = "Việt Nam";

        public const int FULL_NAME_MAX_LENGTH = 200;
        public const int NATIONALITY_NAME_MAX_LENGTH = 100;
        public const int IDENTITY_NO_MAX_LENGTH = 20;
        public const int EMAIL_MAX_LENGTH = 256;
        public const int PHONE_MAX_LENGTH = 20;
        public const int ADDRESS_MAX_LENGTH = 500;
        public const int ORGANIZATION_MAX_LENGTH = 300;
        public const int PRIORITY_NOTE_MAX_LENGTH = 500;
        public const int RESEARCH_TOPIC_MAX_LENGTH = 1000;
        public const int NOTE_MAX_LENGTH = 2000;
        public const int REJECT_REASON_MAX_LENGTH = 1000;
        public const int FILE_NAME_MAX_LENGTH = 255;

        // Số định danh / hộ chiếu làm tên đăng nhập nên chỉ nhận chữ và số
        public const string IDENTITY_NO_PATTERN = "^[A-Za-z0-9]+$";

        // Tệp kèm theo (giấy giới thiệu, đề cương): PDF hoặc ảnh, tuỳ chọn
        public const long ATTACHMENT_MAX_BYTES = 10L * 1024 * 1024;
        public static readonly IReadOnlyDictionary<string, string> ATTACHMENT_MIME_TYPES = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
        };
        public const string ATTACHMENT_OBJECT_KEY_FORMAT = "usage/reader/{0}{1}";
        public const int ATTACHMENT_URL_MINUTES = 10;
        // Thân multipart gồm tệp và các ô khai, chừa thêm 1 MB ngoài tệp
        public const long REGISTER_REQUEST_MAX_BYTES = ATTACHMENT_MAX_BYTES + 1024 * 1024;
        public const string DATE_FORMAT = "dd/MM/yyyy";

        public const string LABEL_FULL_NAME = "Họ và tên";
        public const string LABEL_NATIONALITY_NAME = "Quốc tịch";
        public const string LABEL_IDENTITY_NO = "Số định danh cá nhân / hộ chiếu";
        public const string LABEL_EMAIL = "Thư điện tử";
        public const string LABEL_PHONE = "Điện thoại";
        public const string LABEL_ADDRESS = "Địa chỉ liên hệ";
        public const string LABEL_ORGANIZATION = "Cơ quan công tác";
        public const string LABEL_PRIORITY_NOTE = "Đối tượng ưu tiên";
        public const string LABEL_RESEARCH_TOPIC = "Chủ đề nghiên cứu";
        public const string LABEL_NOTE = "Ghi chú";
        public const string LABEL_ATTACHMENT = "Tên tệp kèm theo";
        public const string LABEL_REJECT_REASON = "Lý do từ chối";
        public const string REQUIRED_FORMAT = "Chưa nhập {0}";
        public const string TEXT_TOO_LONG_FORMAT = "{0} dài quá {1} ký tự";
        public const string IDENTITY_NO_INVALID = "Số định danh / hộ chiếu chỉ gồm chữ và số";
        public const string EMAIL_INVALID = "Thư điện tử không đúng dạng";
        public const string BIRTH_DATE_INVALID = "Ngày sinh không được sau hôm nay";
        public const string ORGANIZATION_SCOPE_INVALID = "Đối tượng Nội bộ / Bên ngoài không hợp lệ";
        public const string ERROR_SEPARATOR = "; ";

        // Trang đăng ký mở cho người chưa đăng nhập: giới hạn số đơn mỗi giờ theo địa chỉ IP, đủ cho phòng đọc dùng chung một mạng
        public const string REGISTER_RATE_LIMIT_POLICY = "reader-register";
        public const int REGISTER_LIMIT_PER_WINDOW = 10;
        public const int REGISTER_LIMIT_WINDOW_MINUTES = 60;

        public const string ACTION_REGISTER = "Đăng ký độc giả";
        public const string ACTION_REVIEW = "Duyệt đăng ký độc giả";
        public const string ACTION_UPDATE = "Cập nhật độc giả";
        public const string AUDIT_REGISTER_FORMAT = "Độc giả {0} ({1}) gửi đăng ký";
        public const string AUDIT_APPROVE_FORMAT = "Duyệt đăng ký độc giả {0} ({1})";
        public const string AUDIT_REJECT_FORMAT = "Từ chối đăng ký độc giả {0} ({1})";
        public const string AUDIT_UPDATE_FORMAT = "Sửa thông tin độc giả {0} ({1})";
        public const string HISTORY_APPROVE_FORMAT = "Cấp tài khoản {0}, đối tượng {1}";
        public const string HISTORY_REJECT_FORMAT = "Lý do: {0}";

        public const string REJECT_MAIL_SUBJECT = "Kết quả đăng ký độc giả kho lưu trữ";
        public const string REJECT_MAIL_BODY_FORMAT = "<p>Xin chào {0},</p><p>Đăng ký sử dụng tài liệu lưu trữ của bạn chưa được chấp nhận.</p>"
            + "<p>Lý do: {1}</p><p>Bạn có thể đăng ký lại sau khi bổ sung thông tin.</p>";
    }
}
