namespace kho.be.shared.Constants.Category
{
    public static class AgencyConst
    {
        public const int STATUS_ACTIVE = 1;
        public const int STATUS_INACTIVE = 2;

        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_ACTIVE] = "Đang hoạt động",
            [STATUS_INACTIVE] = "Ngừng nộp",
        };

        public const int CODE_MAX_LENGTH = 50;
        public const int NAME_MAX_LENGTH = 250;
        public const int SHORT_NAME_MAX_LENGTH = 20;
        public const int PARENT_NAME_MAX_LENGTH = 250;
        public const int ADDRESS_MAX_LENGTH = 500;
        public const int CONTACT_NAME_MAX_LENGTH = 100;
        public const int PHONE_MAX_LENGTH = 20;
        public const int EMAIL_MAX_LENGTH = 100;
        public const int NOTE_MAX_LENGTH = 1000;

        // Mã định danh cơ quan: các khúc chữ hoa / số nối bằng dấu chấm, ví dụ H49.64.33
        public const string CODE_PATTERN = @"^[A-Z0-9]+(\.[A-Z0-9]+)*$";

        public const string NAME_REQUIRED_MESSAGE = "Thiếu tên cơ quan";
        public const string STATUS_INVALID_MESSAGE = "Trạng thái cơ quan nộp không hợp lệ";

        public const string LABEL_CODE = "Mã định danh";
        public const string LABEL_NAME = "Tên cơ quan";
        public const string LABEL_SHORT_NAME = "Ký hiệu viết tắt";
        public const string LABEL_PARENT_NAME = "Cấp trên";
        public const string LABEL_ADDRESS = "Địa chỉ";
        public const string LABEL_CONTACT_NAME = "Người liên hệ";
        public const string LABEL_PHONE = "Số điện thoại";
        public const string LABEL_EMAIL = "Email";
        public const string LABEL_NOTE = "Ghi chú";

        
        public const string TOO_LONG_FORMAT = "{0} dài quá {1} ký tự";
        public const string AUDIT_CREATE_FORMAT = "Thêm cơ quan nộp {0}";
        public const string AUDIT_UPDATE_FORMAT = "Cập nhật cơ quan nộp {0}";
        public const string AUDIT_STATUS_FORMAT = "Đổi trạng thái cơ quan nộp {0} sang {1}";
    }
}
