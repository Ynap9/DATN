namespace kho.be.shared.Constants.Archive
{
    // Sổ phương tiện lưu trữ: thiết bị chứa dữ liệu số của kho (TT05 Đ30.4, NĐ 113 Đ18.2b–c), không quản lý kho giấy
    public static class StorageMediumConst
    {
        public const int TYPE_SERVER_DISK = 1;
        public const int TYPE_STORAGE_ARRAY = 2;
        public const int TYPE_TAPE = 3;
        public const int TYPE_OPTICAL_DISC = 4;
        public const int TYPE_OTHER = 5;

        public static readonly IReadOnlyDictionary<int, string> TYPE_NAMES = new Dictionary<int, string>
        {
            [TYPE_SERVER_DISK] = "Ổ cứng máy chủ",
            [TYPE_STORAGE_ARRAY] = "Mảng lưu trữ",
            [TYPE_TAPE] = "Băng từ",
            [TYPE_OPTICAL_DISC] = "Đĩa quang",
            [TYPE_OTHER] = "Khác",
        };

        public const int PURPOSE_PRIMARY = 1;
        public const int PURPOSE_BACKUP = 2;

        public static readonly IReadOnlyDictionary<int, string> PURPOSE_NAMES = new Dictionary<int, string>
        {
            [PURPOSE_PRIMARY] = "Lưu chính",
            [PURPOSE_BACKUP] = "Sao lưu",
        };

        // Chỉ Đang dùng mới đổi được trạng thái; Đã chuyển đổi và Ngừng dùng là trạng thái cuối
        public const int STATUS_IN_USE = 1;
        public const int STATUS_CONVERTED = 2;
        public const int STATUS_RETIRED = 3;

        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_IN_USE] = "Đang dùng",
            [STATUS_CONVERTED] = "Đã chuyển đổi",
            [STATUS_RETIRED] = "Ngừng dùng",
        };

        // Hạn chuyển đổi sớm hơn ngày hết độ bền ít nhất 01 năm (TT05 Đ30.4)
        public const int CONVERT_BEFORE_END_YEARS = 1;
        // Màn tô vàng phương tiện Đang dùng còn dưới số tháng này tới hạn chuyển đổi
        public const int CONVERT_WARNING_MONTHS = 6;

        // Cờ hạn chuyển đổi, chỉ tính cho phương tiện Đang dùng: sắp tới hạn (dưới 6 tháng) tô vàng, đã qua hạn tô đỏ
        public const int DEADLINE_NONE = 0;
        public const int DEADLINE_SOON = 1;
        public const int DEADLINE_OVERDUE = 2;

        public const int CODE_MAX_LENGTH = 50;
        public const int NAME_MAX_LENGTH = 300;
        public const int SERIAL_NUMBER_MAX_LENGTH = 200;
        public const int LOCATION_MAX_LENGTH = 300;
        public const int NOTE_MAX_LENGTH = 2000;
        public const int DURABILITY_YEARS_MAX = 1000;

        public const string TEXT_TOO_LONG_FORMAT = "Mã tối đa {0} ký tự, tên tối đa {1}, số hiệu {2}, nơi đặt {3}, ghi chú {4}";
        public const string INVALID_VALUE_MESSAGE = "Loại, mục đích, dung lượng hoặc độ bền không hợp lệ";
        public const string AUDIT_CREATE_FORMAT = "Thêm phương tiện lưu trữ {0}";
        public const string AUDIT_UPDATE_FORMAT = "Sửa phương tiện lưu trữ {0}";
        public const string AUDIT_STATUS_FORMAT = "Đổi trạng thái phương tiện lưu trữ {0} sang {1}";
        public const string AUDIT_DELETE_FORMAT = "Xoá phương tiện lưu trữ {0}";
    }
}
