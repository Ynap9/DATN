namespace kho.be.shared.Constants.Archive
{
    public static class FondsConst
    {
        public const int TYPE_FONDS = 1;
        public const int TYPE_WORK = 2;
        public const int TYPE_COLLECTION = 3;

        public static readonly IReadOnlyDictionary<int, string> TYPE_NAMES = new Dictionary<int, string>
        {
            [TYPE_FONDS] = "Phông",
            [TYPE_WORK] = "Công trình",
            [TYPE_COLLECTION] = "Sưu tập",
        };

        public const int STATUS_OPEN = 1;
        public const int STATUS_CLOSED = 2;

        public static readonly IReadOnlyDictionary<int, string> STATUS_NAMES = new Dictionary<int, string>
        {
            [STATUS_OPEN] = "Mở",
            [STATUS_CLOSED] = "Đóng",
        };

        // 6 kiểu phương án phân loại theo hướng dẫn chỉnh lý: cơ cấu tổ chức / mặt hoạt động / vấn đề ghép với thời gian theo hai chiều
        public static readonly IReadOnlyDictionary<int, string> CLASSIFICATION_TYPE_NAMES = new Dictionary<int, string>
        {
            [1] = "Cơ cấu tổ chức – thời gian",
            [2] = "Thời gian – cơ cấu tổ chức",
            [3] = "Mặt hoạt động – thời gian",
            [4] = "Thời gian – mặt hoạt động",
            [5] = "Vấn đề – thời gian",
            [6] = "Thời gian – vấn đề",
        };

        public const int CODE_MAX_LENGTH = 50;
        public const int NAME_MAX_LENGTH = 300;
        public const int LANGUAGE_MAX_LENGTH = 100;
        public const int NOTE_MAX_LENGTH = 1000;
        public const int CLOSE_BASIS_MAX_LENGTH = 500;
        public const int CLOSE_REASON_MAX_LENGTH = 1000;
        public const int GROUP_NAME_MAX_LENGTH = 300;

        // Mã phông: chữ hoa, số, gạch dưới (P_KHCN, ST_VT)
        public const string CODE_PATTERN = "^[A-Z0-9_]{1,50}$";

        public const char LANGUAGE_SEPARATOR = ',';

        // Nhóm lớn / vừa / nhỏ
        public const int MAX_LEVEL = 3;

        public const string UNCLASSIFIED_GROUP_NAME = "Chưa phân loại";

        // Đánh số nhóm lớn theo số La Mã (Hướng dẫn 283 Phụ lục 4)
        public static readonly IReadOnlyList<(int Value, string Symbol)> ROMAN_NUMERALS =
        [
            (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"),
            (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I"),
        ];

        public const int MOVE_UP = 1;
        public const int MOVE_DOWN = 2;

        public static readonly IReadOnlyDictionary<int, string> MOVE_DIRECTION_NAMES = new Dictionary<int, string>
        {
            [MOVE_UP] = "lên",
            [MOVE_DOWN] = "xuống",
        };

        public const string CLOSED_DATE_REQUIRED_MESSAGE = "Thiếu ngày đóng phông";
        public const string CLOSE_TEXT_TOO_LONG_FORMAT = "Lý do tối đa {0} ký tự, căn cứ tối đa {1} ký tự";
        public const string NAME_NOTE_INVALID_FORMAT = "Tên phông bắt buộc, tối đa {0} ký tự; ghi chú tối đa {1} ký tự";
        public const string TYPE_INVALID_MESSAGE = "Loại phông không hợp lệ";
        public const string AGENCY_INACTIVE_MESSAGE = "Cơ quan đã ngừng nộp, không chọn làm cơ quan hình thành";
        public const string GROUP_NAME_INVALID_FORMAT = "Tên nhóm bắt buộc, tối đa {0} ký tự";
        public const string MOVE_DIRECTION_INVALID_MESSAGE = "Hướng chuyển nhóm không hợp lệ";

        public const string AUDIT_CREATE_FORMAT = "Thêm phông {0} · {1}";
        public const string AUDIT_UPDATE_FORMAT = "Sửa phông {0} · {1}";
        public const string AUDIT_CLOSE_FORMAT = "Đóng phông {0} · {1}";
        public const string AUDIT_CLASSIFICATION_FORMAT = "Đổi kiểu phân loại của phông {0} · {1}";
        public const string AUDIT_GROUP_CREATE_FORMAT = "Thêm nhóm {0} vào phương án phân loại của phông {1} · {2}";
        public const string AUDIT_GROUP_RENAME_FORMAT = "Đổi tên nhóm {0} thành {1} của phông {2}";
        public const string AUDIT_GROUP_DELETE_FORMAT = "Xóa nhóm {0} của phông {1}";
        public const string AUDIT_GROUP_MOVE_FORMAT = "Đưa nhóm {0} {1} trong phương án phân loại của phông {2}";
    }
}
