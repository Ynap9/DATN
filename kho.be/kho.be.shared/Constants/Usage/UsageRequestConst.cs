namespace kho.be.shared.Constants.Usage
{
    // Phiếu yêu cầu đọc / sao (TT05 Đ35–39, TT06 Đ21–25, mẫu TT06 PL VII); cung cấp thông tin (Kind 3) dùng chung bảng
    public static class UsageRequestConst
    {
        public const int KIND_READ = 1;
        public const int KIND_COPY = 2;
        public const int KIND_INFO = 3;

        public static readonly IReadOnlyDictionary<int, string> KIND_NAMES = new Dictionary<int, string>
        {
            [KIND_READ] = "Đọc",
            [KIND_COPY] = "Sao",
            [KIND_INFO] = "Cung cấp thông tin",
        };

        // Chờ xét → Đang xét (viên chức có ý kiến dòng đầu) → Đã trả kết quả / Từ chối khi mọi dòng có kết quả; độc giả huỷ khi còn Chờ xét
        public const int STATUS_WAITING = 1;
        public const int STATUS_REVIEWING = 2;
        public const int STATUS_DONE = 3;
        public const int STATUS_REJECTED = 4;
        public const int STATUS_CANCELLED = 5;

        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_WAITING] = "Chờ xét",
            [STATUS_REVIEWING] = "Đang xét",
            [STATUS_DONE] = "Đã trả kết quả",
            [STATUS_REJECTED] = "Từ chối",
            [STATUS_CANCELLED] = "Độc giả huỷ",
        };

        public static readonly int[] OPEN_STATUSES = [STATUS_WAITING, STATUS_REVIEWING];

        // Từng dòng: viên chức Đồng ý / Từ chối; dòng có điều kiện viên chức có ý kiến rồi trình QLNN, QLNN đồng ý / từ chối
        public const int ITEM_STATUS_WAITING = 1;
        public const int ITEM_STATUS_AGREED = 2;
        public const int ITEM_STATUS_REJECTED = 3;
        public const int ITEM_STATUS_AT_STATE = 4;
        public const int ITEM_STATUS_STATE_AGREED = 5;
        public const int ITEM_STATUS_STATE_REJECTED = 6;

        public static readonly IReadOnlyDictionary<int, string> ITEM_STATUS_NAMES = new Dictionary<int, string>
        {
            [ITEM_STATUS_WAITING] = "Chờ xét",
            [ITEM_STATUS_AGREED] = "Đồng ý",
            [ITEM_STATUS_REJECTED] = "Từ chối",
            [ITEM_STATUS_AT_STATE] = "Trình QLNN",
            [ITEM_STATUS_STATE_AGREED] = "QLNN đồng ý",
            [ITEM_STATUS_STATE_REJECTED] = "QLNN từ chối",
        };

        // Dòng đã có ý kiến cuối của viên chức / QLNN, được đưa vào đợt trình Lãnh đạo
        public static readonly int[] ITEM_DECIDED_STATUSES = [ITEM_STATUS_AGREED, ITEM_STATUS_REJECTED, ITEM_STATUS_STATE_AGREED, ITEM_STATUS_STATE_REJECTED];
        public static readonly int[] ITEM_GRANTED_STATUSES = [ITEM_STATUS_AGREED, ITEM_STATUS_STATE_AGREED];

        public const int DELIVERY_ACCOUNT = 1;
        public const int DELIVERY_EMAIL = 2;
        public const int DELIVERY_PICKUP = 3;
        public const int DELIVERY_POST = 4;

        // Cách nhận kết quả (TT05 Đ38.3)
        public static readonly IReadOnlyDictionary<int, string> DELIVERY_NAMES = new Dictionary<int, string>
        {
            [DELIVERY_ACCOUNT] = "Qua tài khoản",
            [DELIVERY_EMAIL] = "Qua thư điện tử",
            [DELIVERY_PICKUP] = "Nhận giấy tại lưu trữ",
            [DELIVERY_POST] = "Gửi theo địa chỉ",
        };

        public const int COPY_FORMAT_DIGITAL = 1;
        public const int COPY_FORMAT_PAPER = 2;

        public static readonly IReadOnlyDictionary<int, string> COPY_FORMAT_NAMES = new Dictionary<int, string>
        {
            [COPY_FORMAT_DIGITAL] = "Bản số",
            [COPY_FORMAT_PAPER] = "Bản giấy",
        };

        public const int AUTH_NONE = 1;
        public const int AUTH_CERTIFIED = 2;
        public const int AUTH_DIP = 3;

        public static readonly IReadOnlyDictionary<int, string> AUTH_NAMES = new Dictionary<int, string>
        {
            [AUTH_NONE] = "Không xác thực",
            [AUTH_CERTIFIED] = "Có xác thực",
            [AUTH_DIP] = "Gói DIP",
        };

        public const string REF_TYPE_USAGE_REQUEST = "UsageRequest";

        public const int CODE_MAX_LENGTH = 20;
        public const int PURPOSE_MAX_LENGTH = 2000;
        public const int RESEARCH_TOPIC_MAX_LENGTH = 1000;
        public const int DELIVERY_ADDRESS_MAX_LENGTH = 500;
        public const int OPINION_MAX_LENGTH = 1000;
        public const int MODE_MAX_LENGTH = 10;
        public const int FILE_NAME_MAX_LENGTH = 255;
        public const int OBJECT_KEY_MAX_LENGTH = 500;

        // Mã phiếu YC-<năm>-<số>, số đánh lại từ 1 mỗi năm
        public const string CODE_PREFIX_FORMAT = "YC-{0}-";
        public const string CODE_FORMAT = "YC-{0}-{1:0000}";
        public const string CREATE_LOCK_SQL = "EXEC sp_getapplock @Resource = N'sudung.UsageRequest.Create', @LockMode = 'Exclusive', @LockOwner = 'Transaction'";
        // Mọi thao tác ghi trên một phiếu nối tiếp nhau để hai người không cùng xét / trình / duyệt chen nhau
        public const string REQUEST_LOCK_SQL = "EXEC sp_getapplock @Resource = {0}, @LockMode = 'Exclusive', @LockOwner = 'Transaction'";
        public const string REQUEST_LOCK_RESOURCE_FORMAT = "sudung.UsageRequest.{0}";

        public const string EVIDENCE_OBJECT_KEY_FORMAT = "usage/request/{0}{1}";
        public const int EVIDENCE_URL_MINUTES = 10;
        // Thân multipart gồm tệp bằng chứng và các ô khai, chừa thêm 1 MB ngoài tệp
        public const long CREATE_REQUEST_MAX_BYTES = ReaderConst.ATTACHMENT_MAX_BYTES + 1024 * 1024;
        public const string DATE_FORMAT = "dd/MM/yyyy";

        public const string LABEL_PURPOSE = "Mục đích";
        public const string LABEL_RESEARCH_TOPIC = "Chủ đề nghiên cứu";
        public const string LABEL_DELIVERY_ADDRESS = "Địa chỉ nhận";
        public const string LABEL_OPINION = "Ý kiến";
        public const string LABEL_REASON = "Lý do";
        public const string LABEL_EVIDENCE = "Tên tệp bằng chứng";
        public const string TEXT_TOO_LONG_FORMAT = "{0} dài quá {1} ký tự";
        public const string KIND_INVALID = "Loại phiếu không hợp lệ";
        public const string DELIVERY_INVALID = "Cách nhận kết quả không hợp lệ";
        public const string COPY_OPTION_INVALID = "Dòng sao phải chọn định dạng và hình thức bản sao";
        public const string ITEM_LIST_FORMAT = "{0}: {1}";
        public const string ERROR_SEPARATOR = "; ";
        public const int ERROR_LIST_LIMIT = 10;

        public const string ACTION_CREATE = "Lập phiếu yêu cầu sử dụng tài liệu";
        public const string ACTION_REVIEW = "Xét phiếu yêu cầu sử dụng tài liệu";
        public const string ACTION_STATE = "Cơ quan QLNN cho ý kiến phiếu yêu cầu";
        public const string ACTION_APPROVE = "Lãnh đạo duyệt phiếu yêu cầu";
        public const string ACTION_UPDATE = "Cập nhật phiếu yêu cầu";
        public const string AUDIT_CREATE_FORMAT = "Độc giả gửi phiếu {0} ({1} dòng)";
        public const string AUDIT_CANCEL_FORMAT = "Độc giả huỷ phiếu {0}";
        public const string AUDIT_REVIEW_FORMAT = "Xét {1} dòng của phiếu {0}";
        public const string AUDIT_SUBMIT_STATE_FORMAT = "Trình QLNN {1} dòng của phiếu {0}";
        public const string AUDIT_STATE_REVIEW_FORMAT = "QLNN cho ý kiến {1} dòng của phiếu {0}";
        public const string AUDIT_SUBMIT_BATCH_FORMAT = "Trình Lãnh đạo đợt {1} của phiếu {0}";
        public const string AUDIT_APPROVE_BATCH_FORMAT = "Duyệt đợt {1} của phiếu {0}";
        public const string AUDIT_RETURN_BATCH_FORMAT = "Trả lại đợt {1} của phiếu {0}";
        public const string AUDIT_PAID_FORMAT = "Xác nhận đã thu phiếu {0}";

        public const string HISTORY_SUBMIT_STATE_FORMAT = "Trình QLNN {0} dòng";
        public const string HISTORY_STATE_REVIEW_FORMAT = "QLNN cho ý kiến {0} dòng";
        public const string HISTORY_SUBMIT_BATCH_FORMAT = "Trình Lãnh đạo đợt {0} ({1} dòng)";
        public const string HISTORY_APPROVE_BATCH_FORMAT = "Duyệt đợt {0}: {1} dòng được duyệt, {2} dòng không duyệt";
        public const string HISTORY_RETURN_BATCH_FORMAT = "Trả lại đợt {0}: {1}";
        public const string HISTORY_PAID = "Xác nhận đã thu";
    }
}
