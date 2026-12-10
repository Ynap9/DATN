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
        public const int DATA_TICKET_MAX_DOCUMENTS = 1000;
        public const int NODE_HOLDERS_MAX = 5;
        public const int ID_CHUNK_SIZE = 1000;

        public const int ENTRY_RETURNS_BEFORE_POOL = 2;

        public const string BULK_UNIT_DOCUMENT = "DOCUMENT";
        public const string BULK_UNIT_BOX = "BOX";
        public const string BULK_UNIT_PROFILE = "PROFILE";
        public static readonly IReadOnlyList<string> BULK_UNITS = [BULK_UNIT_DOCUMENT, BULK_UNIT_BOX, BULK_UNIT_PROFILE];

        public const string BULK_MODE_EVEN = "EVEN";
        public const string BULK_MODE_SEQUENTIAL = "SEQUENTIAL";
        public const string BULK_MODE_ROUND_ROBIN = "ROUND_ROBIN";
        public const string BULK_MODE_MANUAL = "MANUAL";
        public static readonly IReadOnlyList<string> BULK_MODES = [BULK_MODE_EVEN, BULK_MODE_SEQUENTIAL, BULK_MODE_ROUND_ROBIN, BULK_MODE_MANUAL];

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
