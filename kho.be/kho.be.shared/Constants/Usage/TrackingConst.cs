namespace kho.be.shared.Constants.Usage
{
    // Theo dõi hạn chung các việc đang chờ xử lý (NĐ 113 Đ19.1): đăng ký nộp, đăng ký độc giả, phiếu yêu cầu
    public static class TrackingConst
    {
        public const int TYPE_REGISTRATION_CONFIRM = 1;
        public const int TYPE_REGISTRATION_APPROVE = 2;
        public const int TYPE_READER = 3;
        public const int TYPE_REQUEST_READ = 4;
        public const int TYPE_REQUEST_COPY = 5;
        public const int TYPE_REQUEST_INFO = 6;

        public static readonly IReadOnlyDictionary<int, string> TYPE_NAMES = new Dictionary<int, string>
        {
            [TYPE_REGISTRATION_CONFIRM] = "Đăng ký nộp chờ xác nhận",
            [TYPE_REGISTRATION_APPROVE] = "Đăng ký nộp Đã trình",
            [TYPE_READER] = "Đăng ký độc giả",
            [TYPE_REQUEST_READ] = "Phiếu đọc",
            [TYPE_REQUEST_COPY] = "Phiếu sao chép",
            [TYPE_REQUEST_INFO] = "Phiếu cung cấp thông tin",
        };

        public const int STEP_OFFICER = 1;
        public const int STEP_STATE = 2;
        public const int STEP_LEADER = 3;

        public static readonly IReadOnlyDictionary<int, string> STEP_NAMES = new Dictionary<int, string>
        {
            [STEP_OFFICER] = "Viên chức",
            [STEP_STATE] = "QLNN",
            [STEP_LEADER] = "Lãnh đạo",
        };

        public const int DUE_STATE_OVERDUE = 1;
        public const int DUE_STATE_TODAY = 2;
        public const int DUE_STATE_IN_TIME = 3;
        // Bộ lọc gộp Quá hạn và Đến hạn hôm nay
        public const int DUE_STATE_OVERDUE_OR_TODAY = 4;

        public static readonly int[] DUE_STATES = [DUE_STATE_OVERDUE, DUE_STATE_TODAY, DUE_STATE_IN_TIME, DUE_STATE_OVERDUE_OR_TODAY];

        public const int MILESTONE_DUE = 1;
        public const int MILESTONE_OVERDUE = 2;

        public const string RECURRING_JOB_ID = "tracking-remind";
        public const string REF_TYPE_REGISTRATION = "Registration";
        public const string REF_TYPE_READER = "Reader";
        public const string REF_TYPE_REQUEST = "UsageRequest";
        public const string DATE_FORMAT = "dd/MM/yyyy";
        public const string REMIND_TEXT_FORMAT = "{0} {1}, hạn {2}";
    }
}
