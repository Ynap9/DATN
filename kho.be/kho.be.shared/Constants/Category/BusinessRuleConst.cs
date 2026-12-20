namespace kho.be.shared.Constants.Category
{
    public static class BusinessRuleConst
    {
        public const string GROUP_THU_NOP = "THU_NOP";
        public const string GROUP_KHAI_THAC = "KHAI_THAC";
        public const string GROUP_HOI_DAP = "HOI_DAP";
        public const string GROUP_BAO_QUAN = "BAO_QUAN";
        // Cài đặt sinh lịch nghỉ: giá trị ở TextValue, không hiện ở tab Hạn và giới hạn
        public const string GROUP_HOLIDAY = "HOLIDAY";

        public static readonly IReadOnlyDictionary<string, string> GROUP_NAMES = new Dictionary<string, string>
        {
            [GROUP_THU_NOP] = "Thu nộp",
            [GROUP_KHAI_THAC] = "Khai thác",
            [GROUP_HOI_DAP] = "Hỏi đáp",
            [GROUP_BAO_QUAN] = "Bảo quản",
            [GROUP_HOLIDAY] = "Ngày nghỉ",
        };

        public const string CODE_SUBMISSION_REGISTER_CONFIRM = "SUBMISSION_REGISTER_CONFIRM";
        public const string CODE_READER_ACCOUNT_ISSUE = "READER_ACCOUNT_ISSUE";
        public const string CODE_REQUEST_RECEIVE_REVIEW = "REQUEST_RECEIVE_REVIEW";
        public const string CODE_SUBMISSION_PROCESS_APPROVE = "SUBMISSION_PROCESS_APPROVE";
        public const string CODE_SUBMISSION_DEADLINE_WARNING = "SUBMISSION_DEADLINE_WARNING";
        public const string CODE_SUBMISSION_HISTORICAL_DEADLINE_YEARS = "SUBMISSION_HISTORICAL_DEADLINE_YEARS";
        public const string CODE_REVIEW_PUBLIC = "REVIEW_PUBLIC";
        public const string CODE_REVIEW_COPY = "REVIEW_COPY";
        public const string CODE_REVIEW_CONDITIONAL = "REVIEW_CONDITIONAL";
        public const string CODE_REQUEST_MAX_DOSSIERS = "REQUEST_MAX_DOSSIERS";
        public const string CODE_READING_COPY_DURATION = "READING_COPY_DURATION";
        public const string CODE_READING_COPY_PURGE = "READING_COPY_PURGE";
        public const string CODE_QA_REJECT_THRESHOLD = "QA_REJECT_THRESHOLD";
        public const string CODE_COPY_DOWNLOAD_DURATION = "COPY_DOWNLOAD_DURATION";
        public const string CODE_INFO_CATALOG_MAX_FIELDS = "INFO_CATALOG_MAX_FIELDS";
        public const string CODE_SIGNATURE_EXPIRY_WARNING = "SIGNATURE_EXPIRY_WARNING";
        // TT05 Đ30.1 chỉ quy định tần suất sao lưu, không quy định thời gian giữ: mốc giữ bản đầy đủ hằng tháng do cơ quan tự đặt
        public const string CODE_BACKUP_RETENTION_MONTHS = "BACKUP_RETENTION_MONTHS";

        public const string CODE_HOLIDAY_RUN_DATE = "HOLIDAY_RUN_DATE";
        public const string CODE_HOLIDAY_COMPENSATORY_ENABLED = "HOLIDAY_COMPENSATORY_ENABLED";
        public const string CODE_HOLIDAY_NOTIFY_ROLE = "HOLIDAY_NOTIFY_ROLE";

        public const string UNIT_WORKING_DAY = "ngày làm việc";
        public const string UNIT_CALENDAR_DAY = "ngày lịch";
        public const string UNIT_MONTH = "tháng";
        public const string UNIT_YEAR = "năm";
        public const string UNIT_DOSSIER = "hồ sơ";
        public const string UNIT_FIELD = "trường tin";

        // Cách đếm hạn của quy tắc tính bằng ngày; quy tắc không tính bằng ngày để trống
        public const int DAY_TYPE_CALENDAR = 1;
        public const int DAY_TYPE_WORKING = 2;

        // Ngưỡng điểm là tỉ lệ (0, 1], các quy tắc khác là số nguyên dương
        public static readonly IReadOnlyList<string> RATIO_CODES = [CODE_QA_REJECT_THRESHOLD];
        public const decimal RATIO_MAX_VALUE = 1;
        public const decimal INTEGER_MAX_VALUE = 9999;

        public const int GROUP_MAX_LENGTH = 30;
        public const int CODE_MAX_LENGTH = 50;
        public const int NAME_MAX_LENGTH = 300;
        public const int TEXT_VALUE_MAX_LENGTH = 200;
        public const int UNIT_MAX_LENGTH = 50;
        public const int BASIS_MAX_LENGTH = 200;
        public const int VALUE_PRECISION = 18;
        public const int VALUE_SCALE = 4;

        public const string DEFAULT_HOLIDAY_RUN_DATE = "01/10";
        public const string RUN_DATE_FORMAT = "dd/MM";

        
        public const string AUDIT_UPDATE_FORMAT = "Sửa quy tắc {0}: {1:0.####} → {2:0.####}";
    }
}
