namespace kho.be.shared.Constants.Usage
{
    // Bốn sổ phục vụ độc giả theo mẫu TT06/2025 PL VI, PL VIII: chỉ là màn xem + xuất từ dữ liệu sẵn có, cột đúng thứ tự mẫu
    public static class LedgerConst
    {
        public const int KIND_READER = 1;
        public const int KIND_READ_REQUEST = 2;
        public const int KIND_COPY_REQUEST = 3;
        public const int KIND_AUTH = 4;

        // Tên sổ in hoa ở tờ bìa
        public static readonly IReadOnlyDictionary<int, string> KIND_TITLES = new Dictionary<int, string>
        {
            [KIND_READER] = "SỔ ĐĂNG KÝ ĐỘC GIẢ",
            [KIND_READ_REQUEST] = "SỔ ĐĂNG KÝ PHIẾU YÊU CẦU ĐỌC TÀI LIỆU LƯU TRỮ",
            [KIND_COPY_REQUEST] = "SỔ ĐĂNG KÝ PHIẾU YÊU CẦU SAO VÀ XÁC THỰC TÀI LIỆU LƯU TRỮ",
            [KIND_AUTH] = "SỔ XÁC THỰC TÀI LIỆU LƯU TRỮ",
        };

        // PL VI ghi "08 cột" nhưng bảng mẫu có 9 cột kể cả STT: làm đủ như bảng mẫu
        public static readonly IReadOnlyDictionary<int, IReadOnlyList<string>> KIND_HEADERS = new Dictionary<int, IReadOnlyList<string>>
        {
            [KIND_READER] = ["STT", "Ngày/tháng/năm", "Họ và tên độc giả", "Quốc tịch", "Số định danh cá nhân/số thẻ CCCD hoặc số hộ chiếu",
                "Cơ quan công tác", "Chủ đề nghiên cứu", "Địa chỉ, điện thoại", "Ghi chú"],
            [KIND_READ_REQUEST] = ["Số Phiếu yêu cầu", "Ngày/tháng/năm", "Họ tên độc giả", "Tên phông hoặc khối tài liệu, mục lục số",
                "Ký hiệu hồ sơ, tài liệu", "Tổng số hồ sơ"],
            [KIND_COPY_REQUEST] = ["Số Phiếu yêu cầu", "Ngày/tháng/năm", "Họ và tên độc giả", "Tên phông hoặc khối tài liệu, mục lục số",
                "Tổng số trang", "Hình thức xác thực", "Định dạng bản sao", "Ghi chú"],
            [KIND_AUTH] = ["Số xác thực", "Ngày/tháng/năm xác thực", "Tên văn bản/tài liệu", "Số Phiếu yêu cầu", "Người ký xác thực", "Ghi chú"],
        };

        public static readonly IReadOnlyDictionary<int, string> KIND_FILE_NAMES = new Dictionary<int, string>
        {
            [KIND_READER] = "SoDangKyDocGia",
            [KIND_READ_REQUEST] = "SoPhieuYeuCauDoc",
            [KIND_COPY_REQUEST] = "SoPhieuYeuCauSao",
            [KIND_AUTH] = "SoXacThuc",
        };

        public const int PLACE_NAME_MAX_LENGTH = 100;
        public const int EXPORT_MAX_ROWS = 100000;
        public const string EXPORT_TOO_MANY_FORMAT = "Khoảng ngày ra {0} dòng, quá {1} dòng xuất một lần: thu hẹp khoảng ngày";
        public const string EXPORT_FILE_NAME_FORMAT = "{0}_{1}_{2}.xlsx";
        public const string EXPORT_FILE_DATE_FORMAT = "yyyyMMdd";
        public const string EXPORT_SHEET_NAME = "Sổ";
        public const string DATE_FORMAT = "dd/MM/yyyy";
        // Địa danh và thời gian sử dụng sổ ở cuối tờ bìa
        public const string COVER_PLACE_TIME_FORMAT = "{0}, {1} - {2}";
        public const string VALUE_SEPARATOR = "; ";
        public const string LINE_SEPARATOR = ", ";
        // Cột "Tên phông hoặc khối tài liệu, mục lục số": tên phông, tên nhóm hồ sơ trong phông làm khối tài liệu
        public const string FONDS_GROUP_FORMAT = "{0}, {1}";
    }
}
