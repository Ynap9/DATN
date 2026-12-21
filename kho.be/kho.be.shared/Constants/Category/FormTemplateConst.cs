namespace kho.be.shared.Constants.Category
{
    // Trường số liệu của mẫu: Columns khác null là bảng, dữ liệu là danh sách dòng (mỗi dòng một mảng ô theo thứ tự cột)
    public record FormDataField(string Name, IReadOnlyList<string>? Columns = null);

    public record FormTemplateDefinition(string Code, string Name, int Source, string Module, string Basis, IReadOnlyList<FormDataField> DataFields);

    public static class FormTemplateConst
    {
        public const int CODE_MAX_LENGTH = 30;
        public const int NAME_MAX_LENGTH = 300;
        public const int MODULE_MAX_LENGTH = 30;
        public const int BASIS_MAX_LENGTH = 200;
        public const int TEXT_VALUE_MAX_LENGTH = 200;

        public const string CODE_PL7_01 = "PL7_01";
        public const string CODE_PL7_02 = "PL7_02";
        public const string CODE_PL7_03 = "PL7_03";
        public const string CODE_PL7_04 = "PL7_04";
        public const string CODE_BB_NHANGOI = "BB_NHANGOI";
        public const string CODE_BB_THUNOP = "BB_THUNOP";
        public const string CODE_BB_GIAONHAN = "BB_GIAONHAN";
        public const string CODE_BB_TRALAI = "BB_TRALAI";
        public const string CODE_QD_PHEDUYET = "QD_PHEDUYET";
        public const string CODE_BC_XULY = "BC_XULY";
        public const string CODE_DM_HETGT = "DM_HETGT";
        public const string CODE_KQ_THAMDINH = "KQ_THAMDINH";

        // Mẫu TT05 giữ đúng chữ và bố cục Phụ lục VII; mẫu kho soạn theo thể thức NĐ 30/2020 (Quyết định Mẫu 1.2, Báo cáo Mẫu 1.4),
        // nội dung đúng các ý TT05 liệt kê; biên bản theo khung TT16/2014 Phụ lục III (căn cứ, thành phần hai bên, số bản lập)
        public const int SOURCE_TT05 = 1;
        public const int SOURCE_KHO = 2;

        public static readonly IReadOnlyDictionary<int, string> SOURCE_NAMES = new Dictionary<int, string>
        {
            [SOURCE_TT05] = "Mẫu TT05",
            [SOURCE_KHO] = "Kho soạn",
        };

        public const string MODULE_THU_NOP = "THU_NOP";
        public const string MODULE_BAO_QUAN = "BAO_QUAN";
        public const string MODULE_HUY = "HUY";

        public static readonly IReadOnlyDictionary<string, string> MODULE_NAMES = new Dictionary<string, string>
        {
            [MODULE_THU_NOP] = "Thu nộp",
            [MODULE_BAO_QUAN] = "Bảo quản",
            [MODULE_HUY] = "Huỷ",
        };

        // Ô chữ quản trị sửa được; khoá trùng tên trường số liệu in trên mẫu ({{CoQuanChuQuan}}...)
        public const string TEXT_GOVERNING_BODY = "CoQuanChuQuan";
        public const string TEXT_ARCHIVE_NAME = "TenLuuTruLichSu";
        public const string TEXT_SIGNER_TITLE = "ChucDanhNguoiKy";
        public const string TEXT_SIGNER_NAME = "HoTenNguoiKy";
        // Dòng "Theo đề nghị của …" của Quyết định (NĐ 30/2020 Mẫu 1.2): chức danh người đứng đầu đơn vị trình, chỉ mẫu Quyết định có
        public const string TEXT_PROPOSER = "NguoiDeNghi";

        public static readonly IReadOnlyDictionary<string, string> TEXT_LABELS = new Dictionary<string, string>
        {
            [TEXT_GOVERNING_BODY] = "Cơ quan chủ quản",
            [TEXT_ARCHIVE_NAME] = "Tên lưu trữ lịch sử",
            [TEXT_SIGNER_TITLE] = "Chức danh người ký",
            [TEXT_SIGNER_NAME] = "Họ tên người ký",
            [TEXT_PROPOSER] = "Theo đề nghị của",
        };

        public static readonly IReadOnlyDictionary<string, string> TEXT_DEFAULTS = new Dictionary<string, string>
        {
            [TEXT_GOVERNING_BODY] = "SỞ NỘI VỤ TỈNH QUẢNG NINH",
            [TEXT_ARCHIVE_NAME] = "TRUNG TÂM LƯU TRỮ LỊCH SỬ",
            [TEXT_SIGNER_TITLE] = "GIÁM ĐỐC",
            // Họ tên người ký để trống (xem trước in {{HoTenNguoiKy}}): quản trị phải điền tên thật, tránh văn bản in tên giả
            [TEXT_SIGNER_NAME] = string.Empty,
            // Đơn vị trình phê duyệt tuỳ tổ chức của từng lưu trữ lịch sử: để trống cho quản trị điền
            [TEXT_PROPOSER] = string.Empty,
        };

        // Người ký của mẫu TT05 in đúng chữ của mẫu nên chỉ có 2 ô
        public static readonly IReadOnlyList<string> TT05_TEXT_KEYS = [TEXT_GOVERNING_BODY, TEXT_ARCHIVE_NAME];
        public static readonly IReadOnlyList<string> KHO_TEXT_KEYS = [TEXT_GOVERNING_BODY, TEXT_ARCHIVE_NAME, TEXT_SIGNER_TITLE, TEXT_SIGNER_NAME];

        public static readonly IReadOnlyList<string> DECISION_TEXT_KEYS = [.. KHO_TEXT_KEYS, TEXT_PROPOSER];

        // Kết quả thẩm định do cơ quan quản lý nhà nước lập (TT05 Đ50.2), không mang tên lưu trữ lịch sử và người ký của kho
        public static readonly IReadOnlyList<string> APPRAISAL_TEXT_KEYS = [TEXT_GOVERNING_BODY];

        public static IReadOnlyList<string> TextKeysOf(string code, int source) =>
            source == SOURCE_TT05 ? TT05_TEXT_KEYS
                : code == CODE_QD_PHEDUYET ? DECISION_TEXT_KEYS
                : code == CODE_KQ_THAMDINH ? APPRAISAL_TEXT_KEYS : KHO_TEXT_KEYS;

        public const string FIELD_SO_KY_HIEU = "SoKyHieu";
        public const string FIELD_DIA_DANH = "DiaDanh";
        public const string FIELD_NGAY_LAP = "NgayLap";
        // Căn cứ thứ hai của biên bản (TT16/2014 PL III: "Căn cứ … (kế hoạch công tác, kế hoạch thu thập tài liệu)")
        public const string FIELD_CAN_CU = "CanCu";

        private static readonly string[] CheckColumns = ["TT", "Nội dung", "Kết quả: Bình thường", "Kết quả: Lỗi", "Ghi chú"];

        public static readonly IReadOnlyList<FormTemplateDefinition> DEFINITIONS =
        [
            new(CODE_PL7_01, "Biên bản kiểm tra tài liệu lưu trữ số", SOURCE_TT05, MODULE_BAO_QUAN, "TT05 PL VII mẫu 01",
            [
                new("ThoiGian"), new("NguoiKiemTra"), new("DiaChiThietBi"), new("NoiDungKiemTra"),
                new("KetQuaKiemTra", CheckColumns), new("DeXuatKhacPhuc"),
            ]),
            new(CODE_PL7_02, "Nhật ký sao lưu tài liệu lưu trữ số", SOURCE_TT05, MODULE_BAO_QUAN, "TT05 PL VII mẫu 02",
            [
                new("NhatKySaoLuu", ["STT", "Phương thức nội dung", "Thời gian", "Tên tệp tin/ Thư mục", "Mã phương tiện lưu trữ", "Người sao lưu"]),
            ]),
            new(CODE_PL7_03, "Biên bản sao lưu tài liệu lưu trữ số", SOURCE_TT05, MODULE_BAO_QUAN, "TT05 PL VII mẫu 03",
            [
                new("ThoiGian"), new("DiaDiem"), new("NguoiSaoLuu"), new("MaPhuongTienCu"), new("MaPhuongTienMoi"), new("PhuongThucSaoLuu"),
                new("TenCoSoDuLieu"), new("NoiDungSaoLuu"), new("DungLuongSaoLuu"), new("LoiSaoLuu"), new("GiaiPhapKhacPhuc"), new("KetQua"),
            ]),
            new(CODE_PL7_04, "Biên bản xử lý sự cố và phục hồi tài liệu lưu trữ số", SOURCE_TT05, MODULE_BAO_QUAN, "TT05 PL VII mẫu 04",
            [
                new("ThoiGian"), new("NguoiPhucHoi"), new("LyDoPhucHoi"), new("DiaChiThietBi"), new("TenTepPhucHoi"),
                new("NoiDungPhucHoi", CheckColumns), new("LoiPhucHoi"), new("KetQua"),
            ]),
            new(CODE_BB_NHANGOI, "Biên bản thu nộp hồ sơ, tài liệu (nộp trực tiếp)", SOURCE_KHO, MODULE_THU_NOP, "TT05 Đ22.2đ",
            [
                new(FIELD_SO_KY_HIEU), new(FIELD_DIA_DANH), new(FIELD_NGAY_LAP), new("MaDangKy"), new("MaCoQuanNop"), new("TenCoQuanNop"), new("SoLanNop"),
                new("TongSoTheoDangKy"), new("TongSoGiaoNhan"), new("TongDungLuong"), new("TongSoThietBi"), new("MoTaThietBi"),
                new("ThoiGianGiaoNhan"), new("NguoiGiao"), new("NguoiNhan"), new("GhiChu"), new(FIELD_CAN_CU), new("ChucVuNguoiGiao"), new("ChucVuNguoiNhan"),
            ]),
            new(CODE_BB_THUNOP, "Biên bản thu nộp hồ sơ, tài liệu", SOURCE_KHO, MODULE_THU_NOP, "TT05 Đ25.2",
            [
                new(FIELD_SO_KY_HIEU), new(FIELD_DIA_DANH), new(FIELD_NGAY_LAP), new("MaDangKy"), new("MaCoQuanNop"), new("TenCoQuanNop"), new("SoLanNop"),
                new("TongSoTheoDangKy"), new("TongSoThuNop"), new("TongSoDuocDuyet"), new("TongSoTraLai"), new("ThoiGianThuNop"),
                new("NguoiThuNop"), new("DaiDienCoQuanNop"), new("GhiChu"), new(FIELD_CAN_CU), new("ChucVuNguoiThuNop"), new("ChucVuDaiDienCoQuanNop"),
            ]),
            new(CODE_BB_GIAONHAN, "Biên bản giao nhận hồ sơ, tài liệu vào lưu trữ lịch sử", SOURCE_KHO, MODULE_THU_NOP, "TT05 Đ25.5a; khung TT16/2014 PL III",
            [
                new(FIELD_SO_KY_HIEU), new(FIELD_DIA_DANH), new(FIELD_NGAY_LAP), new("TenCoQuanNop"), new("SoQuyetDinh"),
                new("NguoiGiao"), new("ChucVuNguoiGiao"), new("NguoiNhan"), new("ChucVuNguoiNhan"),
                new("TenPhong"), new("ThoiGianTaiLieu"), new("TongSoGiaoNhan"), new("TongDungLuong"), new("SoLuongMucLuc"),
                new("MucLucHoSo", ["Số TT", "Mã hồ sơ", "Tiêu đề hồ sơ", "Thời gian tài liệu", "Số trang", "Ghi chú"]),
                new("CoSoDuLieu"), new("VanBanHuongDan"), new("DanhMucMat"), new("TinhTrangTaiLieu"),
            ]),
            new(CODE_BB_TRALAI, "Biên bản hồ sơ, tài liệu trả lại", SOURCE_KHO, MODULE_THU_NOP, "TT05 Đ25.4, 25.5a; khung TT16/2014 PL III",
            [
                new(FIELD_SO_KY_HIEU), new(FIELD_DIA_DANH), new(FIELD_NGAY_LAP), new("TenCoQuanNop"), new("SoLanNop"), new("SoQuyetDinh"),
                new("ChucVuNguoiGiao"), new("ChucVuNguoiNhan"),
                new("DanhSachTraLai", ["Số TT", "Mã hồ sơ", "Tiêu đề", "Lý do không được duyệt"]), new("HinhThucTraLai"), new("ThoiGianTraLai"),
                new("NguoiGiao"), new("NguoiNhan"),
            ]),
            new(CODE_QD_PHEDUYET, "Quyết định phê duyệt hồ sơ, tài liệu nộp", SOURCE_KHO, MODULE_THU_NOP, "TT05 Đ25.1a",
            [
                new(FIELD_SO_KY_HIEU), new(FIELD_DIA_DANH), new(FIELD_NGAY_LAP), new("SoBaoCao"), new("TenCoQuanNop"), new("SoLanNop"), new("TongSoDuocDuyet"),
            ]),
            new(CODE_BC_XULY, "Báo cáo kết quả xử lý nghiệp vụ", SOURCE_KHO, MODULE_THU_NOP, "TT05 Đ24.4",
            [
                new(FIELD_SO_KY_HIEU), new(FIELD_DIA_DANH), new(FIELD_NGAY_LAP), new("TenCoQuanNop"), new("SoLanNop"), new("TongSoDeXuat"), new("TongSoDat"),
                new("TongSoKhongDat"), new("DanhSachKhongDat", ["Số TT", "Mã hồ sơ", "Tiêu đề", "Lý do không đạt"]), new("DeXuatCoQuan"),
                new("DeXuatNguoiPheDuyet"), new("NguoiLap"), new("ChucVuNguoiLap"),
            ]),
            new(CODE_DM_HETGT, "Danh mục tài liệu lưu trữ số hết giá trị", SOURCE_KHO, MODULE_HUY, "TT05 Đ48.4",
            [
                new(FIELD_SO_KY_HIEU), new(FIELD_DIA_DANH), new(FIELD_NGAY_LAP), new("TenPhong"),
                new("DanhSachHoSo", ["Số thứ tự", "Mã lưu trữ hồ sơ", "Tiêu đề hồ sơ", "Thời hạn lưu trữ", "Tổng số tài liệu", "Tổng số trang", "Lý do hủy", "Ghi chú"]),
                new("DanhSachTaiLieu", ["Số thứ tự", "Mã lưu trữ tài liệu", "Tên loại và trích yếu nội dung", "Thời hạn lưu trữ", "Tổng số trang", "Lý do hủy", "Ghi chú"]),
            ]),
            new(CODE_KQ_THAMDINH, "Kết quả thẩm định đề nghị huỷ tài liệu", SOURCE_KHO, MODULE_HUY, "TT05 Đ50.2",
            [
                new("MaDeNghi"), new("NamDanhMuc"), new("NgayThamDinh"), new("NguoiThamDinh"), new("YKienChung"), new("SoDongDongY"), new("SoDongKhongDongY"),
                new("KetQuaThamDinh", ["Số TT", "Mã hồ sơ, tài liệu", "Tiêu đề", "Lý do hủy", "Kết quả", "Ý kiến"]),
            ]),
        ];

        public static FormTemplateDefinition? Find(string code) => DEFINITIONS.FirstOrDefault(d => d.Code == code);

        // Dữ liệu mẫu cố định cho xem trước khi chưa có luồng nào gọi mẫu với dữ liệu thật
        public static readonly IReadOnlyDictionary<string, object?> SAMPLE_DATA = new Dictionary<string, object?>
        {
            [FIELD_SO_KY_HIEU] = "15/TTLTLS",
            [FIELD_DIA_DANH] = "Quảng Ninh",
            [FIELD_NGAY_LAP] = "ngày 18 tháng 12 năm 2026",
            ["MaDangKy"] = "DK.2026.0042",
            ["MaCoQuanNop"] = "H49.64.33",
            ["TenCoQuanNop"] = "Ủy ban nhân dân thành phố Hạ Long",
            ["SoLanNop"] = "3",
            ["TongSoTheoDangKy"] = "120 hồ sơ, 2.450 tài liệu",
            ["TongSoGiaoNhan"] = "118 hồ sơ, 2.401 tài liệu",
            ["TongDungLuong"] = "18,6 GB",
            ["TongSoThietBi"] = "1",
            ["MoTaThietBi"] = "01 ổ cứng di động USB 3.0 dung lượng 1 TB, niêm phong nguyên vẹn, kết nối đọc bình thường",
            ["ThoiGianGiaoNhan"] = "09 giờ 00, ngày 18 tháng 12 năm 2026",
            ["NguoiGiao"] = "Trần Văn B",
            ["NguoiNhan"] = "Lê Thị C",
            ["GhiChu"] = "Không",
            ["TongSoThuNop"] = "118 hồ sơ, 2.401 tài liệu",
            ["TongSoDuocDuyet"] = "115 hồ sơ, 2.360 tài liệu",
            ["TongSoTraLai"] = "3 hồ sơ, 41 tài liệu",
            ["ThoiGianThuNop"] = "ngày 18 tháng 12 năm 2026",
            ["NguoiThuNop"] = "Lê Thị C",
            ["DaiDienCoQuanNop"] = "Phạm Văn D",
            ["SoQuyetDinh"] = "27/QĐ-TTLTLS ngày 15 tháng 12 năm 2026",
            ["SoBaoCao"] = "12/BC-TTLTLS ngày 10 tháng 12 năm 2026",
            ["TongSoDeXuat"] = "118 hồ sơ, 2.401 tài liệu",
            ["TongSoDat"] = "115 hồ sơ, 2.360 tài liệu",
            ["TongSoKhongDat"] = "3 hồ sơ, 41 tài liệu",
            ["DeXuatCoQuan"] = "Bổ sung tệp tin còn thiếu của 2 hồ sơ và nộp lại trong lần nộp sau",
            ["DeXuatNguoiPheDuyet"] = "Phê duyệt 115 hồ sơ đạt; trả lại 3 hồ sơ không đạt",
            [FIELD_CAN_CU] = "Kế hoạch thu thập tài liệu năm 2026 của Trung tâm Lưu trữ lịch sử",
            ["ChucVuNguoiGiao"] = "Chánh Văn phòng",
            ["ChucVuNguoiNhan"] = "Viên chức lưu trữ",
            ["ChucVuNguoiThuNop"] = "Viên chức lưu trữ",
            ["ChucVuDaiDienCoQuanNop"] = "Chánh Văn phòng",
            ["TenPhong"] = "Phông Ủy ban nhân dân thành phố Hạ Long",
            ["ThoiGianTaiLieu"] = "1995 - 2001",
            ["SoLuongMucLuc"] = "01 quyển",
            ["CoSoDuLieu"] = "Cơ sở dữ liệu hồ sơ, tài liệu nộp lưu lần 3 trên Hệ thống",
            ["VanBanHuongDan"] = "Lịch sử đơn vị hình thành phông, lịch sử phông, phương án phân loại, hướng dẫn xác định giá trị tài liệu",
            ["DanhMucMat"] = "Không",
            ["TinhTrangTaiLieu"] = "Gói tin toàn vẹn, kiểm tra virus và tính xác thực đạt",
            ["NguoiLap"] = "Lê Thị C",
            ["ChucVuNguoiLap"] = "Viên chức lưu trữ",
            ["HinhThucTraLai"] = "Tải về từ tài khoản của cơ quan, tổ chức nộp",
            ["ThoiGianTraLai"] = "ngày 18 tháng 12 năm 2026",
            ["MucLucHoSo"] = new List<string[]>
            {
                new[] { "1", "H49.64.33.2001.160", "Hồ sơ quy hoạch chung xây dựng thành phố Hạ Long năm 2001", "05/01/2001 - 28/06/2001", "186", "" },
                new[] { "2", "H49.64.33.2001.161", "Hồ sơ cấp phép xây dựng khu đô thị Hùng Thắng", "2001", "102", "" },
            },
            ["DanhSachTraLai"] = new List<string[]>
            {
                new[] { "1", "H49.64.33.2001.170", "Hồ sơ hội nghị tổng kết năm 2001", "Thiếu tệp tin văn bản số 3" },
                new[] { "2", "H49.64.33.2001.171", "Hồ sơ thi đua khen thưởng năm 2001", "Mã hồ sơ trùng hồ sơ đã lưu" },
            },
            ["DanhSachKhongDat"] = new List<string[]>
            {
                new[] { "1", "H49.64.33.2001.170", "Hồ sơ hội nghị tổng kết năm 2001", "Thiếu tệp tin văn bản số 3" },
                new[] { "2", "H49.64.33.2001.171", "Hồ sơ thi đua khen thưởng năm 2001", "Mã hồ sơ trùng hồ sơ đã lưu" },
            },
            ["DanhSachHoSo"] = new List<string[]>
            {
                new[] { "1", "H49.64.33.1995.012", "Hồ sơ hội nghị giao ban quý I năm 1995", "10 năm", "8", "35", "Hết thời hạn lưu trữ", "" },
                new[] { "2", "H49.64.33.2001.160", "Hồ sơ quy hoạch chung xây dựng thành phố Hạ Long năm 2001", "Vĩnh viễn", "24", "186", "Trùng lặp", "Bản trùng" },
            },
            ["DanhSachTaiLieu"] = new List<string[]>
            {
                new[] { "1", "H49.64.33.1995.012.03", "Công văn về việc tổ chức giao ban quý I năm 1995", "10 năm", "2", "Hết thời hạn lưu trữ", "" },
            },
            ["MaDeNghi"] = "HUY-2026-001",
            ["NamDanhMuc"] = "2026",
            ["NgayThamDinh"] = "18/12/2026",
            ["NguoiThamDinh"] = "Nguyễn Văn E",
            ["YKienChung"] = "Đồng ý huỷ hồ sơ đã hết thời hạn lưu trữ, giữ lại hồ sơ còn giá trị nghiên cứu",
            ["SoDongDongY"] = "1",
            ["SoDongKhongDongY"] = "1",
            ["KetQuaThamDinh"] = new List<string[]>
            {
                new[] { "1", "H49.64.33.1995.012", "Hồ sơ hội nghị giao ban quý I năm 1995", "Hết thời hạn lưu trữ", "Đồng ý huỷ", "" },
                new[] { "2", "H49.64.33.1995.020", "Hồ sơ khảo sát địa chất năm 1995", "Hết thời hạn lưu trữ", "Không đồng ý", "Còn giá trị nghiên cứu" },
            },
            ["ThoiGian"] = "ngày 18 tháng 12 năm 2026",
            ["NguoiKiemTra"] = "Lê Thị C",
            ["DiaChiThietBi"] = "Máy chủ lưu trữ KHO-01, phòng máy tầng 2",
            ["NoiDungKiemTra"] = "Kiểm tra định kỳ tính toàn vẹn dữ liệu tài liệu lưu trữ số",
            ["KetQuaKiemTra"] = new List<string[]>
            {
                new[] { "1", "Đối chiếu mã băm SHA-256 của 2.360 tệp tin", "x", "", "" },
                new[] { "2", "Đọc thử ngẫu nhiên 50 tệp tin", "x", "", "" },
            },
            ["DeXuatKhacPhuc"] = "Không",
            ["NhatKySaoLuu"] = new List<string[]>
            {
                new[] { "1", "Sao lưu toàn bộ", "18/12/2026 22:00", "/kho/aip/2026", "BL-2026-12", "Lê Thị C" },
                new[] { "2", "Sao lưu gia tăng", "19/12/2026 22:00", "/kho/aip/2026", "BL-2026-12", "Lê Thị C" },
            },
            ["DiaDiem"] = "Phòng máy chủ, Trung tâm Lưu trữ lịch sử",
            ["NguoiSaoLuu"] = "Lê Thị C",
            ["MaPhuongTienCu"] = "BL-2025-12",
            ["MaPhuongTienMoi"] = "BL-2026-12",
            ["PhuongThucSaoLuu"] = "Sao lưu toàn bộ sang băng từ LTO-9",
            ["TenCoSoDuLieu"] = "KHO_DB",
            ["NoiDungSaoLuu"] = "Cơ sở dữ liệu và gói AIP năm 2026",
            ["DungLuongSaoLuu"] = "1,2 TB",
            ["LoiSaoLuu"] = "Không",
            ["GiaiPhapKhacPhuc"] = "Không",
            ["KetQua"] = "Hoàn thành, đã kiểm tra đọc lại",
            ["NguoiPhucHoi"] = "Lê Thị C",
            ["LyDoPhucHoi"] = "Ổ đĩa máy chủ KHO-01 hỏng",
            ["TenTepPhucHoi"] = "kho_db_20261217.bak, ngày 17/12/2026",
            ["NoiDungPhucHoi"] = new List<string[]>
            {
                new[] { "1", "Phục hồi cơ sở dữ liệu KHO_DB", "x", "", "" },
                new[] { "2", "Đối chiếu mã băm gói AIP", "x", "", "" },
            },
            ["LoiPhucHoi"] = "Không",
        };

        
        public const string AUDIT_TEXT_CHANGE_FORMAT = "{0}: {1} → {2}";
        public const string AUDIT_CHANGE_SEPARATOR = "; ";
        public const string AUDIT_UPDATE_TEXTS_FORMAT = "Sửa ô chữ biểu mẫu {0}: {1}";
    }
}
