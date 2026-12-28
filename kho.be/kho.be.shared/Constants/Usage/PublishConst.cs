namespace kho.be.shared.Constants.Usage
{
    public static class PublishConst
    {
        // Mức công bố hồ sơ cho độc giả; hồ sơ vào kho mặc định Ẩn
        public const int LEVEL_HIDDEN = 1;
        public const int LEVEL_CATALOG = 2;
        public const int LEVEL_FULL_TEXT = 3;

        public static readonly IReadOnlyDictionary<int, string> LEVEL_NAMES = new Dictionary<int, string>
        {
            [LEVEL_HIDDEN] = "Ẩn",
            [LEVEL_CATALOG] = "Công bố mục lục",
            [LEVEL_FULL_TEXT] = "Công bố toàn văn",
        };

        public const int STATUS_PENDING = 1;
        public const int STATUS_APPROVED = 2;
        public const int STATUS_REJECTED = 3;

        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_PENDING] = "Chờ duyệt",
            [STATUS_APPROVED] = "Đã duyệt",
            [STATUS_REJECTED] = "Từ chối",
        };

        // Chế độ sử dụng của hồ sơ (bảng mã mode): có điều kiện chỉ khai thác qua phiếu nên không công bố toàn văn; mật không công bố
        public const string MODE_CONDITIONAL = "02";
        public const string MODE_SECRET = "03";

        public const int REASON_MAX_LENGTH = 2000;
        public const int DECISION_NOTE_MAX_LENGTH = 2000;
        public const int CODE_MAX_LENGTH = 20;
        public const int SKIP_REASON_MAX_LENGTH = 200;
        public const int MAX_DOSSIERS_PER_REQUEST = 1000;

        // Mã đề xuất CB-<năm>-<số>, số đánh lại từ 1 mỗi năm
        public const string CODE_PREFIX_FORMAT = "CB-{0}-";
        public const string CODE_FORMAT = "CB-{0}-{1:000}";
        // Khoá ứng dụng theo transaction: tạo đề xuất tuần tự để hai người không cùng đề xuất một hồ sơ và không trùng số mã
        public const string CREATE_LOCK_SQL = "EXEC sp_getapplock @Resource = N'sudung.PublishRequest.Create', @LockMode = 'Exclusive', @LockOwner = 'Transaction'";

        public const string REF_TYPE_REQUEST = "PublishRequest";

        public const string TEXT_TOO_LONG_FORMAT = "Lý do / ý kiến tối đa {0} ký tự";
        public const string TOO_MANY_DOSSIERS_FORMAT = "Một đề xuất tối đa {0} hồ sơ";
        public const string DOSSIER_LIST_FORMAT = "{0}: {1}";
        public const string DOSSIER_REQUEST_FORMAT = "{0} ({1})";
        public const string LIST_SEPARATOR = ", ";
        public const int MESSAGE_FILE_CODE_LIMIT = 10;
        public const string MESSAGE_MORE_FORMAT = "{0} và {1} hồ sơ khác";

        public const string SKIP_NOT_ACTIVE = "Hồ sơ không còn Đang lưu";
        public const string SKIP_CONDITIONAL = "Hồ sơ đã chuyển sang có điều kiện, không công bố toàn văn";
        public const string SKIP_SECRET = "Hồ sơ đã chuyển sang mật, không công bố";

        public const string AUDIT_CREATE_FORMAT = "Đề xuất công bố {0}: {1} hồ sơ";
        public const string AUDIT_PUBLISH_FORMAT = "Công bố hồ sơ {0}: {1} → {2} theo đề xuất {3}";
        public const string AUDIT_LOWER_BY_MODE_FORMAT = "Hạ mức công bố hồ sơ {0}: {1} → {2} do đổi chế độ sử dụng";
        public const string AUDIT_APPROVE_FORMAT = "Duyệt đề xuất công bố {0}: áp {1} hồ sơ, bỏ qua {2}";
        public const string AUDIT_REJECT_FORMAT = "Từ chối đề xuất công bố {0}";
        public const string AUDIT_TOPIC_PUBLIC_FORMAT = "Trưng bày chuyên đề {0}: {1}";
        public const string TOPIC_PUBLIC_ON = "công khai";
        public const string TOPIC_PUBLIC_OFF = "không công khai";

        public const string NOTIFY_CREATED_BODY_FORMAT = "Đề xuất {0}: {1} hồ sơ, lý do: {2}";
        public const string NOTIFY_APPROVED_BODY_FORMAT = "Đề xuất {0} đã được duyệt: áp {1} hồ sơ, bỏ qua {2}";
        public const string NOTIFY_REJECTED_BODY_FORMAT = "Đề xuất {0} bị từ chối: {1}";
    }
}
