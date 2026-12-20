namespace kho.be.shared.Constants.Usage
{
    public static class AccessLogConst
    {
        // Hành động mở tệp tài liệu lưu trữ (TT05 Đ26, NĐ 113 Đ18.2)
        public const int ACTION_VIEW_DOCUMENT = 1;
        public const int ACTION_VIEW_AIP = 2;
        public const int ACTION_READER_VIEW = 3;
        public const int ACTION_REQUEST_READ = 4;

        public static readonly IReadOnlyDictionary<int, string> ACTION_NAMES = new Dictionary<int, string>
        {
            [ACTION_VIEW_DOCUMENT] = "Xem văn bản nội bộ",
            [ACTION_VIEW_AIP] = "Xem gói AIP",
            [ACTION_READER_VIEW] = "Độc giả xem văn bản công bố",
            [ACTION_REQUEST_READ] = "Độc giả đọc theo phiếu",
        };

        public const int USER_NAME_MAX_LENGTH = 250;
        // Đủ cho IPv6 dạng dài nhất
        public const int IP_ADDRESS_MAX_LENGTH = 45;

        public const int EXPORT_MAX_ROWS = 100000;
        public const string EXPORT_TOO_MANY_FORMAT = "Bộ lọc ra {0} dòng, quá {1} dòng xuất một lần: thu hẹp khoảng ngày";
        public const string EXPORT_FILE_NAME_FORMAT = "NhatKyTruyCap_{0}_{1}.xlsx";
        public const string EXPORT_FILE_DATE_FORMAT = "yyyyMMdd";
        public const string EXPORT_SHEET_NAME = "Nhật ký truy cập";
        public const string EXPORT_TIME_FORMAT = "dd/MM/yyyy HH:mm:ss";
        public static readonly IReadOnlyList<string> EXPORT_HEADERS = ["Thời điểm", "Người", "Tài khoản", "Hành động", "Mã hồ sơ", "Mã văn bản", "Địa chỉ IP"];
    }
}
