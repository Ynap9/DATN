namespace sh.be.shared.Constants.Operation
{
    public static class AssignmentConst
    {
        public const int MODE_MANUAL = 1;
        public const int MODE_RANDOM = 2;
        public const int MODE_AUTO = 3;

        public const int STATUS_ACTIVE = 1;
        // Số người nhập tối đa mỗi lần phân QA
        public const int QA_REVIEWER_MAX_PER_REQUEST = 50;
        public const int STATUS_CANCELLED = 2;
        public const int STATUS_DONE = 3;

        public const int ITEMS_PER_REQUEST_MAX = 1000;
        public const int MAX_PAGE_SIZE = 200;
        public const int PROFILE_PAGE_SIZE_DEFAULT = 200;
        public const int DATA_TICKET_MAX_DOCUMENTS = 10000;
        public const int NODE_HOLDERS_MAX = 5;
        public const int ID_CHUNK_SIZE = 1000;

        public const int ENTRY_RETURNS_BEFORE_POOL = 2;

        public const string BULK_UNIT_DOCUMENT = "DOCUMENT";
        public const string BULK_UNIT_BOX = "BOX";
        public const string BULK_UNIT_PROFILE = "PROFILE";
        public static readonly IReadOnlyList<string> BULK_UNITS = [BULK_UNIT_DOCUMENT, BULK_UNIT_BOX, BULK_UNIT_PROFILE];

        public const string BULK_MODE_BY_PROGRESS = "BY_PROGRESS";
        public const string BULK_MODE_EVEN = "EVEN";
        public const string BULK_MODE_SEQUENTIAL = "SEQUENTIAL";
        public const string BULK_MODE_ROUND_ROBIN = "ROUND_ROBIN";
        public const string BULK_MODE_MANUAL = "MANUAL";
        public static readonly IReadOnlyList<string> BULK_MODES =
            [BULK_MODE_BY_PROGRESS, BULK_MODE_EVEN, BULK_MODE_SEQUENTIAL, BULK_MODE_ROUND_ROBIN, BULK_MODE_MANUAL];

        // Năng suất của cách chia Theo tiến độ: văn bản kiểm lần đầu mỗi ngày lịch trên mọi dự án, trung bình trượt mũ
        public const int PRODUCTIVITY_WINDOW_DAYS = 14;
        public const double PRODUCTIVITY_EWMA_ALPHA = 0.3;
        public const int PRODUCTIVITY_MIN_DAYS = 3;
        public const double PRODUCTIVITY_UNKNOWN_DOCUMENTS_PER_DAY = 1;
        // Thời điểm xong chênh không quá ngần này coi như bằng nhau, ưu tiên người có cùng hộp
        public const double BY_PROGRESS_SAME_BOX_EPSILON_DAYS = 0.2;
        public const string SPEED_SOURCE_SELF = "SELF";
        public const string SPEED_SOURCE_GROUP_MEDIAN = "GROUP_MEDIAN";
        public const string SPEED_SOURCE_NONE = "NONE";
        public static readonly IReadOnlyList<string> ESTIMATED_SPEED_SOURCES = [SPEED_SOURCE_GROUP_MEDIAN, SPEED_SOURCE_NONE];
        public const string BY_PROGRESS_DATA_ONLY_MESSAGE = "Cách chia Theo tiến độ chỉ dùng cho Nhập liệu";
        public const string BY_PROGRESS_ESTIMATED_WARNING_FORMAT = "{0} người đang dùng năng suất ước lượng, nên giao đợt nhỏ rồi chia tiếp sau vài ngày.";

        public const int BULK_ASSIGNEES_MAX = 50;

        public const string BULK_RANGE_DOCUMENT_FORMAT = "#{0} – #{1}";
        public const string BULK_RANGE_NODE_FORMAT = "{0} – {1}";
        public const string BULK_NODE_LABEL_FORMAT = "{0} › {1}";
        public const string BULK_NO_BOX_LABEL = "(Không hộp)";
        public const string BULK_QA_BATCH_OPEN_FORMAT = "Đợt #{0} đang mở";
        public const string BULK_QA_BATCH_NEW_LABEL = "Đợt mới";
        public const string BULK_SAME_AS_ENTRY_WARNING_FORMAT = "{0} văn bản do chính những người này từng nhập nên chưa giao được.";
        public const string DONE_DOCUMENTS_WARNING_FORMAT = "{0} văn bản đã xong, không giao";
    }
}
