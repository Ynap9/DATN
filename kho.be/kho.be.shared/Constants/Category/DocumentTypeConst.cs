using kho.be.shared.Constants.Packaging;

namespace kho.be.shared.Constants.Category
{
    public static class DocumentTypeConst
    {
        public const int SOURCE_TT05 = 1;
        public const int SOURCE_INTERNAL = 2;

        public const int CODE_MAX_LENGTH = 10;
        public const int NAME_MAX_LENGTH = 200;
        public const int FIELD_CODE_MAX_LENGTH = 50;
        public const int FIELD_LABEL_MAX_LENGTH = 200;
        public const int FIELD_TEXT_MAX_LENGTH = 4000;

        // Mã trường nội bộ: chữ Latin không dấu dạng camelCase, bắt đầu bằng chữ thường
        public const string FIELD_CODE_PATTERN = "^[a-z][A-Za-z0-9]{0,49}$";

        public static readonly IReadOnlyList<int> INTERNAL_DATA_TYPES =
            [PackageSchemaFieldConst.DATA_TYPE_TEXT, PackageSchemaFieldConst.DATA_TYPE_NUMBER, PackageSchemaFieldConst.DATA_TYPE_DATE];

        // Mã định danh và tên loại do gói quyết định. Chế độ sử dụng đổi ở hồ sơ: một văn bản Mật thì cả hồ sơ phải Mật
        public static readonly IReadOnlyList<string> LOCKED_ALLOW_EDIT_FIELDS = ["docId", "typeName", "mode"];

        public static readonly IReadOnlyList<string> DEFAULT_ALLOW_EDIT_FIELDS =
            ["codeNumber", "codeNotation", "issuedDate", "organName", "subject", "inforSign", "keyword", "maintenance", "description"];

        public static readonly IReadOnlyList<string> DEFAULT_SEARCHABLE_FIELDS =
            ["issuedDate", "organName", "subject", "keyword", "maintenance", "mode"];

        public static readonly IReadOnlyList<string> DEFAULT_SHOW_ON_TABLE_FIELDS =
            ["docId", "codeNumber", "codeNotation", "issuedDate", "subject", "organName", "typeName"];

        // Các trường còn lại xếp sau theo thứ tự trong lược đồ đóng gói
        public static readonly IReadOnlyList<string> DEFAULT_FIELD_ORDERS =
        [
            "docId", "typeName", "codeNumber", "codeNotation", "issuedDate", "organName", "subject", "inforSign", "keyword",
            "numberOfPage", "maintenance", "mode", "description",
        ];

        
        public const string FIELD_LABEL_INVALID_FORMAT = "Tên hiển thị của trường {0} bắt buộc, tối đa {1} ký tự";
        public const string LABEL_INVALID_FORMAT = "Tên hiển thị bắt buộc, tối đa {0} ký tự";
        public const string AUDIT_UPDATE_FIELDS_FORMAT = "Cập nhật trường của loại văn bản {0} · {1}";
        public const string AUDIT_CREATE_INTERNAL_FORMAT = "Thêm trường nội bộ {0} vào loại văn bản {1} · {2}";
        public const string AUDIT_UPDATE_INTERNAL_FORMAT = "Sửa trường nội bộ {0} của loại văn bản {1}";
        public const string AUDIT_DELETE_INTERNAL_FORMAT = "Xóa trường nội bộ {0} của loại văn bản {1}";
        public const string AUDIT_COPY_FORMAT = "Chép cấu hình từ loại văn bản {0} · {1} sang {2} · {3}: {4} trường TT05, thêm {5} trường nội bộ";
    }
}
