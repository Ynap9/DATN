namespace kho.be.shared.Constants.Archive
{
    public static class ArchiveEditLogConst
    {
        public const int TARGET_DOSSIER = 1;
        public const int TARGET_DOCUMENT = 2;

        public const int KIND_EDIT = 1;
        public const int KIND_RESTORE = 2;
        public const int KIND_MOVE_GROUP = 3;
        public const int KIND_RETAIN = 4;
        // Dòng đổi vị trí / trạng thái, không phải lần sửa đặc tả: không khôi phục được, không tính vào số lần sửa
        public static readonly IReadOnlyList<int> NON_EDIT_KINDS = [KIND_MOVE_GROUP, KIND_RETAIN];

        // Thẻ TT05 của hồ sơ viên chức sửa được; mã hồ sơ, số văn bản, số trang, dự phòng do gói / hệ thống quyết định
        public static readonly IReadOnlyList<string> DOSSIER_EDITABLE_ELEMENTS =
        [
            ArchiveConst.ELEMENT_TITLE, ArchiveConst.ELEMENT_SOURCE, ArchiveConst.ELEMENT_START_DATE, ArchiveConst.ELEMENT_END_DATE, ArchiveConst.ELEMENT_LANGUAGE,
            ArchiveConst.ELEMENT_KEYWORD, ArchiveConst.ELEMENT_NUMBER_OF_PAPER, ArchiveConst.ELEMENT_MAINTENANCE, ArchiveConst.ELEMENT_MODE,
            ArchiveConst.ELEMENT_FORMAT, ArchiveConst.ELEMENT_INFOR_SIGN, ArchiveConst.ELEMENT_CONFIDENCE_LEVEL, ArchiveConst.ELEMENT_PAPER_FILE_CODE,
            ArchiveConst.ELEMENT_DESCRIPTION,
        ];

        public static readonly IReadOnlyList<string> DOSSIER_REQUIRED_ELEMENTS =
        [
            ArchiveConst.ELEMENT_TITLE, ArchiveConst.ELEMENT_START_DATE, ArchiveConst.ELEMENT_END_DATE, ArchiveConst.ELEMENT_LANGUAGE,
            ArchiveConst.ELEMENT_MAINTENANCE, ArchiveConst.ELEMENT_MODE,
        ];

        // Thời hạn từ dài tới ngắn (Luật Lưu trữ 2024 Đ15.4: hồ sơ theo văn bản có thời hạn dài nhất); mã 07 Khác không so
        public static readonly IReadOnlyList<string> MAINTENANCE_ORDER = ["01", "02", "03", "04", "05", "06"];

        public const string INITIAL_NOTE = "Đọc từ EAD.xml của gói khi tiếp nhận";
        public const string BOOLEAN_TRUE_TEXT = "Có";
        public const string BOOLEAN_FALSE_TEXT = "Không";

        public const string MAINTENANCE_TOO_SHORT_FORMAT = "{0} văn bản trong hồ sơ có thời hạn {1}. Sửa thời hạn của văn bản trước, hoặc giữ thời hạn hồ sơ.";
        public const string DOCUMENT_MAINTENANCE_TOO_LONG_FORMAT = "Thời hạn văn bản {0} dài hơn thời hạn hồ sơ {1}, sửa thời hạn hồ sơ trước";
        public const string FIELD_NOT_EDITABLE_FORMAT = "Trường {0} không cho sửa";
        public const string EVENT_DETAIL_FORMAT = "{0} · {1}";
        public const string EVENT_RESTORE_DETAIL_FORMAT = "Khôi phục {0} · {1}";
        public const string FIELD_SEPARATOR = ", ";
        public const string ERROR_SEPARATOR = "; ";
        public const string AUDIT_EDIT_FORMAT = "{0}: {1}";

        public const string STATUS_FIELD = "status";
        public const string STATUS_LABEL = "Trạng thái";

        public const string MOVE_GROUP_FIELD = "group";
        public const string MOVE_GROUP_LABEL = "Nhóm";
        // Tên nhóm kèm số thứ tự đầy đủ như cây phông: "2.1.1. Đăng ký kết hôn"
        public const string GROUP_TEXT_FORMAT = "{0} {1}";
        public const string AUDIT_MOVE_GROUP_FORMAT = "{0} hồ sơ sang {1}: {2}";
    }
}
