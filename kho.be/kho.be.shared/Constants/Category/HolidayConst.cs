namespace kho.be.shared.Constants.Category
{
    public static class HolidayConst
    {
        public const int CALENDAR_SOLAR = 1;
        public const int CALENDAR_LUNAR = 2;

        public static readonly IReadOnlyDictionary<int, string> CALENDAR_NAMES = new Dictionary<int, string>
        {
            [CALENDAR_SOLAR] = "Dương",
            [CALENDAR_LUNAR] = "Âm",
        };

        // Lễ, Nghỉ bù thêm ngày nghỉ; Làm bù biến một Thứ Bảy / Chủ nhật thành ngày làm việc
        public const int KIND_HOLIDAY = 1;
        public const int KIND_COMPENSATORY_OFF = 2;
        public const int KIND_COMPENSATORY_WORK = 3;

        public static readonly IReadOnlyDictionary<int, string> KIND_NAMES = new Dictionary<int, string>
        {
            [KIND_HOLIDAY] = "Lễ",
            [KIND_COMPENSATORY_OFF] = "Nghỉ bù",
            [KIND_COMPENSATORY_WORK] = "Làm bù",
        };

        public const int SOURCE_AUTO = 1;
        public const int SOURCE_EDITED = 2;
        public const int SOURCE_MANUAL = 3;

        public static readonly IReadOnlyDictionary<int, string> SOURCE_NAMES = new Dictionary<int, string>
        {
            [SOURCE_AUTO] = "Tự sinh",
            [SOURCE_EDITED] = "Sửa tay",
            [SOURCE_MANUAL] = "Thêm tay",
        };

        public const int YEAR_DRAFT = 1;
        public const int YEAR_CONFIRMED = 2;

        public static readonly IReadOnlyDictionary<int, string> YEAR_STATUS_NAMES = new Dictionary<int, string>
        {
            [YEAR_DRAFT] = "Dự kiến",
            [YEAR_CONFIRMED] = "Đã xác nhận",
        };

        public const int NAME_MAX_LENGTH = 200;
        public const int NOTE_MAX_LENGTH = 500;
        public const int MIN_YEAR = 1900;
        public const int MAX_YEAR = 2199;
        public const int MONTHS_PER_YEAR = 12;
        public const int LUNAR_MAX_DAY = 30;
        // Khối nghỉ dài nhất một quy tắc sinh ra (chặn số ngày nhập nhầm)
        public const int MAX_DAY_COUNT = 30;

        // Năm nhuận dùng để kiểm ngày / tháng dương lịch của quy tắc, để 29/02 vẫn hợp lệ
        public const int LEAP_REFERENCE_YEAR = 2000;

        public const string COMPENSATORY_OFF_NAME_FORMAT = "Nghỉ bù {0:dd/MM} trùng {1}";
        public const string SATURDAY_NAME = "Thứ Bảy";
        public const string SUNDAY_NAME = "Chủ nhật";

        public const string NOTIFY_REF_TYPE = "HOLIDAY_YEAR";
        public const string GENERATE_RECURRING_JOB_ID = "holiday-generate";

        // Thuật toán đổi âm lịch Hồ Ngọc Đức: lịch Việt Nam tính điểm sóc theo múi giờ +7 (lịch Trung Quốc +8 nên có năm lệch ngày)
        public const double LUNAR_TIME_ZONE = 7;
        public const double LUNAR_SYNODIC_MONTH = 29.530588853;
        // Ngày Julian của điểm sóc mốc đầu năm 1900, gốc đếm số tháng âm
        public const double LUNAR_NEW_MOON_EPOCH_JD = 2415021.076998695;
        public const int LUNAR_MONTH11_EPOCH_JD = 2415021;
        // Ngày Julian của mốc J2000 (12:00 01/01/2000), gốc tính kinh độ mặt trời
        public const double JULIAN_J2000 = 2451545.0;
        public const double JULIAN_DAYS_PER_CENTURY = 36525;
        public const int JULIAN_GREGORIAN_OFFSET = 32045;
        // Tháng âm mà lúc sóc mặt trời đã ở cung này trở lên thì không chứa Đông chí, tháng 11 là tháng trước đó
        public const int LUNAR_WINTER_SOLSTICE_SECTOR = 9;
        public const int LUNAR_MONTH_11 = 11;
        public const int LUNAR_MONTHS_PER_YEAR = 12;
        public const int LUNAR_MAX_MONTHS_SCAN = 14;
        // Hai tháng 11 âm cách nhau quá số ngày này thì năm âm có tháng nhuận
        public const int LUNAR_LEAP_YEAR_MIN_DAYS = 365;

        
        public const string NOTIFY_SUBJECT_FORMAT = "Lịch nghỉ năm {0} ({1})";
        public const string AUDIT_GENERATE_FORMAT = "Sinh lịch nghỉ năm {0}: {1} dòng tự sinh, giữ {2} dòng sửa / thêm tay";
        public const string AUDIT_CONFIRM_FORMAT = "Xác nhận lịch nghỉ năm {0}";
        public const string AUDIT_CREATE_FORMAT = "Thêm ngày nghỉ {0} {1:dd/MM/yyyy} – {2:dd/MM/yyyy}";
        public const string AUDIT_UPDATE_FORMAT = "Sửa ngày nghỉ {0} năm {1}";
        public const string AUDIT_DELETE_FORMAT = "Xoá ngày nghỉ {0} {1:dd/MM/yyyy} – {2:dd/MM/yyyy}";
        public const string AUDIT_RULE_CREATE_FORMAT = "Thêm quy tắc ngày lễ {0}";
        public const string AUDIT_RULE_UPDATE_FORMAT = "Sửa quy tắc ngày lễ {0}";
    }
}
