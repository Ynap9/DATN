using sh.be.shared.Constants.Auth;

namespace sh.be.shared.Constants.Construction
{
    public static class QaAssignmentConst
    {
        public const string MODE_FULL = "FULL";
        public const string MODE_SAMPLE = "SAMPLE";
        public static readonly IReadOnlyList<string> MODES = [MODE_FULL, MODE_SAMPLE];
        public const int MODE_MAX_LENGTH = 10;

        public const decimal DEFAULT_SAMPLE_PERCENT = 30;
        public const decimal SAMPLE_PERCENT_MIN = 1;
        public const decimal SAMPLE_PERCENT_MAX = 100;
        public const decimal DEFAULT_THRESHOLD_PERCENT = 50;
        public const string DEFAULT_STRATEGY = "SIMPLE_RANDOM";
        public const bool DEFAULT_STOP_EARLY = true;

        public const decimal THRESHOLD_MIN = 1;
        public const decimal THRESHOLD_MAX = 100;
        public const string STRATEGY_CODE_PATTERN = "^[A-Z0-9_]{1,30}$";
        public const int STRATEGY_CODE_MAX_LENGTH = 30;
        public const int STRATEGY_PARAMS_MAX_LENGTH = 1000;

        // Phiếu chấm mẫu đã tạo nhưng chưa bốc mẫu (chờ người nhập nộp xong phiếu)
        public const string TICKET_STATUS_WAITING = "WAITING";
        public const string TICKET_STATUS_ACTIVE = "ACTIVE";
        public const string TICKET_STATUS_PASSED = "PASSED";
        public const string TICKET_STATUS_REJECTED = "REJECTED";
        public const string TICKET_STATUS_CANCELLED = "CANCELLED";
        public const int TICKET_STATUS_MAX_LENGTH = 20;
        public const int TICKET_MAX_DOCUMENTS = 5000;
        public const int UPDATE_CHUNK_SIZE = 1000;
        // Phiếu chấm mẫu chưa xong: chặn tắt chấm mẫu, tạo trùng, thu hồi / chuyển
        public static readonly IReadOnlyList<string> OPEN_SAMPLE_STATUSES = [TICKET_STATUS_WAITING, TICKET_STATUS_ACTIVE, TICKET_STATUS_REJECTED];
        // Lý do của văn bản bị trả theo cả phiếu: {0} phiếu, {1} số mẫu sai, {2} số mẫu, {3} ngưỡng %
        public const string SAMPLE_REJECT_REASON_FORMAT = "Phiếu QA #{0} không đạt ({1}/{2} mẫu sai, ngưỡng {3:0.##}%), rà lại toàn bộ";
        // Mô tả lượt tự đạt của văn bản ngoài mẫu: {0} phiếu, {1} số mẫu đạt, {2} số mẫu
        public const string AUTO_PASS_DESCRIPTION_FORMAT = "Tự đạt theo mẫu phiếu QA #{0} ({1}/{2} mẫu đạt)";
        public const string CANCEL_REASON_EMPTY = "phiếu không còn văn bản";

        public static readonly IReadOnlyList<string> SUBMISSION_USER_ROLES = [RoleConstants.ROLE_DATA, RoleConstants.ROLE_QA];
        public const int SUBMISSION_USER_ROLE_MAX_LENGTH = 20;
    }
}
