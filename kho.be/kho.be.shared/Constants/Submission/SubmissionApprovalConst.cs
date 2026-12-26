using kho.be.shared.Constants.Category;

namespace kho.be.shared.Constants.Submission
{
    // Ô nhập tay của một văn bản phê duyệt: Key trùng tên trường số liệu của mẫu N08; Required là ô mẫu in {{Tên}} khi thiếu
    public record MinutesInputField(string Key, string Label, bool Required = false);

    // Phê duyệt thu nộp (TT05 Đ25): quyết định, biên bản ký số trên kho, trả lại phần không duyệt
    public static class SubmissionApprovalConst
    {
        // Văn bản của một đăng ký: quyết định phê duyệt (kèm báo cáo, mục lục được duyệt, danh sách không đạt) và 4 biên bản
        public const int MINUTES_KIND_DECISION = 1;
        public const int MINUTES_KIND_SUBMISSION = 2;
        public const int MINUTES_KIND_HANDOVER_PACKAGE = 3;
        public const int MINUTES_KIND_DELIVERY = 4;
        public const int MINUTES_KIND_RETURN = 5;

        public static readonly IReadOnlyDictionary<int, string> MINUTES_KIND_NAMES = new Dictionary<int, string>
        {
            [MINUTES_KIND_DECISION] = "Quyết định phê duyệt",
            [MINUTES_KIND_SUBMISSION] = "Biên bản thu nộp",
            [MINUTES_KIND_HANDOVER_PACKAGE] = "Biên bản nhận gói",
            [MINUTES_KIND_DELIVERY] = "Biên bản giao nhận",
            [MINUTES_KIND_RETURN] = "Biên bản trả lại",
        };

        // Biên bản giao nhận / trả lại cần cả cơ quan nộp ký (TT05 Đ25.5a, b); các văn bản khác chỉ lưu trữ ký
        public const int MINUTES_STATUS_DRAFT = 1;
        public const int MINUTES_STATUS_ARCHIVE_SIGNED = 2;
        public const int MINUTES_STATUS_BOTH_SIGNED = 3;

        public static readonly IReadOnlyDictionary<int, string> MINUTES_STATUS_NAMES = new Dictionary<int, string>
        {
            [MINUTES_STATUS_DRAFT] = "Nháp",
            [MINUTES_STATUS_ARCHIVE_SIGNED] = "Lưu trữ đã ký",
            [MINUTES_STATUS_BOTH_SIGNED] = "Hai bên đã ký",
        };

        // Mẫu N08 của từng văn bản
        public static readonly IReadOnlyDictionary<int, string> MINUTES_TEMPLATE_CODES = new Dictionary<int, string>
        {
            [MINUTES_KIND_DECISION] = FormTemplateConst.CODE_QD_PHEDUYET,
            [MINUTES_KIND_SUBMISSION] = FormTemplateConst.CODE_BB_THUNOP,
            [MINUTES_KIND_HANDOVER_PACKAGE] = FormTemplateConst.CODE_BB_NHANGOI,
            [MINUTES_KIND_DELIVERY] = FormTemplateConst.CODE_BB_GIAONHAN,
            [MINUTES_KIND_RETURN] = FormTemplateConst.CODE_BB_TRALAI,
        };

        private static readonly MinutesInputField SymbolNo = new(FormTemplateConst.FIELD_SO_KY_HIEU, "Số, ký hiệu", true);
        private static readonly MinutesInputField PlaceName = new(FormTemplateConst.FIELD_DIA_DANH, "Địa danh", true);
        private static readonly MinutesInputField Basis = new(FormTemplateConst.FIELD_CAN_CU, "Căn cứ (kế hoạch thu thập tài liệu)");
        private static readonly MinutesInputField Note = new("GhiChu", "Ghi chú");
        private static readonly MinutesInputField[] GiverReceiver =
        [
            new("NguoiGiao", "Người giao", true), new("ChucVuNguoiGiao", "Chức vụ người giao"),
            new("NguoiNhan", "Người nhận", true), new("ChucVuNguoiNhan", "Chức vụ người nhận"),
        ];

        // Số, ký hiệu và ngày lập của Quyết định lấy từ số, ngày quyết định đã nhập khi duyệt
        public static readonly IReadOnlyDictionary<int, IReadOnlyList<MinutesInputField>> MINUTES_INPUT_FIELDS = new Dictionary<int, IReadOnlyList<MinutesInputField>>
        {
            [MINUTES_KIND_DECISION] = [PlaceName, new("SoBaoCao", "Số báo cáo kết quả xử lý nghiệp vụ", true)],
            [MINUTES_KIND_SUBMISSION] =
            [
                SymbolNo, PlaceName, Basis, new("ThoiGianThuNop", "Thời gian thu nộp", true),
                new("DaiDienCoQuanNop", "Đại diện cơ quan nộp"), new("ChucVuDaiDienCoQuanNop", "Chức vụ đại diện cơ quan nộp"),
                new("NguoiThuNop", "Người thu nộp", true), new("ChucVuNguoiThuNop", "Chức vụ người thu nộp"), Note,
            ],
            [MINUTES_KIND_HANDOVER_PACKAGE] =
            [
                SymbolNo, PlaceName, Basis, new("TongSoThietBi", "Tổng số thiết bị lưu trữ", true), new("MoTaThietBi", "Mô tả thiết bị", true),
                new("ThoiGianGiaoNhan", "Thời gian giao nhận", true), .. GiverReceiver, Note,
            ],
            [MINUTES_KIND_DELIVERY] =
            [
                SymbolNo, PlaceName, new("NguoiGiao", "Người giao"), new("ChucVuNguoiGiao", "Chức vụ người giao"),
                new("NguoiNhan", "Người nhận"), new("ChucVuNguoiNhan", "Chức vụ người nhận"),
                new("TenPhong", "Tên phông (khối) tài liệu"), new("ThoiGianTaiLieu", "Thời gian của tài liệu"),
                new("CoSoDuLieu", "Cơ sở dữ liệu hồ sơ, tài liệu nộp lưu"), new("VanBanHuongDan", "Các văn bản hướng dẫn chỉnh lý"),
                new("DanhMucMat", "Danh mục tài liệu mật"), new("TinhTrangTaiLieu", "Tình trạng vật lý của tài liệu"),
            ],
            [MINUTES_KIND_RETURN] =
            [
                SymbolNo, PlaceName, .. GiverReceiver, new("HinhThucTraLai", "Hình thức trả lại", true), new("ThoiGianTraLai", "Thời gian trả lại", true),
            ],
        };

        public static readonly IReadOnlyList<int> AGENCY_SIGN_KINDS = [MINUTES_KIND_DELIVERY, MINUTES_KIND_RETURN];
        // Mỗi lần nộp có một mục lục hồ sơ nộp lưu
        public const string CATALOG_QUANTITY = "01";
        public const string MINUTES_SIGNED_OBJECT_KEY_FORMAT = "submission/registration/{0}/minutes/{1}_signed_{2}.pdf";
        public const string MINUTES_AGENCY_OBJECT_KEY_FORMAT = "submission/registration/{0}/minutes/{1}_agency_{2}.pdf";
        // Thư mục bản đã ký trong lô ký: "<mã đăng ký>_PheDuyet"
        public const string SIGNED_FOLDER_FORMAT = "{0}_PheDuyet";
        // Bản muốn xem: bản sinh, bản lưu trữ đã ký, bản cơ quan nộp ký thêm
        public const int FILE_VERSION_GENERATED = 1;
        public const int FILE_VERSION_SIGNED = 2;
        public const int FILE_VERSION_AGENCY_SIGNED = 3;
        public const string FILE_NAME_SIGNED_SUFFIX = "_DaKy";
        public const string FILE_NAME_AGENCY_SUFFIX = "_HaiBenDaKy";
        public const string AUDIT_SIGNING_BATCH_FORMAT = "Tạo lô ký văn bản phê duyệt đăng ký {0}";
        public const string AUDIT_AGENCY_SIGNED_FORMAT = "Tải lên {0} cơ quan nộp đã ký, đăng ký {1}";
        // ZIP hồ sơ không đạt trả cơ quan nộp (TT05 Đ25.4b): mỗi hồ sơ một thư mục theo mã hồ sơ
        public const string RETURN_OBJECT_KEY_FORMAT = "submission/registration/{0}/return/{1}.zip";
        public const string RETURN_FILE_NAME_FORMAT = "HoSoKhongDat_{0}.zip";
        public const string RETURN_ZIP_CONTENT_TYPE = "application/zip";
        public const int RETURN_ZIP_BUFFER_BYTES = 81920;
        public const string RETURN_EMPTY_NAME = "_";
        public const string RETURN_EXCLUSIVE_KEY_FORMAT = "SUBMISSION_RETURN_ZIP:{0}";
        public const string RETURN_ENTRY_FORMAT = "{0}/{1}";
        public const string RETURN_EAD_DOC_NAME_FORMAT = "{0}{1}.xml";
        public const string RETURN_DUPLICATE_NAME_FORMAT = "{0}_{1}{2}";
        public const string RETURN_FAILED_MESSAGE = "Nén hồ sơ không đạt bị lỗi, bấm tạo lại";
        public const int RETURN_STATUS_NONE = 0;
        public const int RETURN_STATUS_WAITING = 1;
        public const int RETURN_STATUS_RUNNING = 2;
        public const int RETURN_STATUS_READY = 3;
        public const int RETURN_STATUS_FAILED = 4;
        public static readonly IReadOnlyDictionary<int, string> RETURN_STATUS_NAMES = new Dictionary<int, string>
        {
            { RETURN_STATUS_NONE, "Chưa tạo" },
            { RETURN_STATUS_WAITING, "Chờ nén" },
            { RETURN_STATUS_RUNNING, "Đang nén" },
            { RETURN_STATUS_READY, "Sẵn sàng tải" },
            { RETURN_STATUS_FAILED, "Lỗi" },
        };
        public const string AUDIT_GENERATE_FORMAT = "Sinh văn bản phê duyệt đăng ký {0}";
        public const int MINUTES_INPUT_MAX_LENGTH = 1000;
        public const string MINUTES_INPUT_TOO_LONG_FORMAT = "Mỗi ô tối đa {0} ký tự";
        // "<tên văn bản>: <ô thiếu>, <ô thiếu>"; các văn bản cách nhau "; "
        public const string MINUTES_MISSING_FORMAT = "{0}: {1}";
        public const string MINUTES_MISSING_SEPARATOR = "; ";
        public const string FIELD_SEPARATOR = ", ";
        public const string COUNT_FORMAT = "{0} hồ sơ, {1} tài liệu";
        public const string CATALOG_COUNT_FORMAT = "{0} hồ sơ";
        public const string YEAR_RANGE_FORMAT = "{0} - {1}";
        // "12/QĐ-LT ngày 20 tháng 12 năm 2026" cho ô Số quyết định / Số báo cáo
        public const string DOCUMENT_NO_FORMAT = "{0} ngày {1}";
        public const string LONG_DATE_FORMAT = "dd 'tháng' MM 'năm' yyyy";
        public const string MINUTES_OBJECT_KEY_FORMAT = "submission/registration/{0}/minutes/{1}_{2}.pdf";
        public const string MINUTES_FILE_NAME_FORMAT = "{0}_{1}.pdf";
        public static readonly IReadOnlyDictionary<int, string> MINUTES_FILE_PREFIXES = new Dictionary<int, string>
        {
            [MINUTES_KIND_DECISION] = "QuyetDinhPheDuyet",
            [MINUTES_KIND_SUBMISSION] = "BienBanThuNop",
            [MINUTES_KIND_HANDOVER_PACKAGE] = "BienBanNhanGoi",
            [MINUTES_KIND_DELIVERY] = "BienBanGiaoNhan",
            [MINUTES_KIND_RETURN] = "BienBanTraLai",
        };
        // Phụ lục kèm Quyết định (TT05 Đ25.1a)
        public const string APPENDIX_PASSED_TITLE = "MỤC LỤC HỒ SƠ, TÀI LIỆU THU NỘP ĐƯỢC PHÊ DUYỆT";
        public const string APPENDIX_FAILED_TITLE = "DANH SÁCH HỒ SƠ, TÀI LIỆU KHÔNG ĐẠT";
        public const string APPENDIX_SUBTITLE_FORMAT = "(Kèm theo Quyết định số {0})";
        public static readonly IReadOnlyList<string> APPENDIX_PASSED_COLUMNS = ["Số TT", "Mã hồ sơ", "Tiêu đề hồ sơ", "Thời gian tài liệu", "Số tài liệu"];
        public static readonly IReadOnlyList<double> APPENDIX_PASSED_WEIGHTS = [0.8, 3, 4.6, 2, 1.2];
        public static readonly IReadOnlyList<string> APPENDIX_FAILED_COLUMNS = ["Số TT", "Mã hồ sơ", "Tiêu đề", "Lý do không đạt"];
        public static readonly IReadOnlyList<double> APPENDIX_FAILED_WEIGHTS = [0.9, 3, 4.1, 3.5];
        public const string APPENDIX_EMPTY = "Không có";

        public const int DECISION_NO_MAX_LENGTH = 50;
        public const string DECISION_NO_TOO_LONG_FORMAT = "Số quyết định tối đa {0} ký tự";
        public const int SEND_BACK_REASON_MAX_LENGTH = 1000;
        public const string SEND_BACK_REASON_TOO_LONG_FORMAT = "Lý do trả về tối đa {0} ký tự";
        // Hồ sơ đạt mà đã có hồ sơ Đang lưu cùng mã (vào kho sau khi quyết trùng): liệt kê mã để viên chức quyết lại
        public const string FILE_CODE_ACTIVE_FORMAT = "Hồ sơ đạt trùng mã hồ sơ đang lưu: {0}. Trả về để quyết trùng lại";

        // Danh sách Phê duyệt: đăng ký Đã trình và đã duyệt (sinh, ký văn bản sau khi duyệt)
        public static readonly IReadOnlyList<int> APPROVAL_STATUSES = [SubmissionConst.REGISTRATION_STATUS_PROPOSED, SubmissionConst.REGISTRATION_STATUS_COMPLETED];

        public const string HISTORY_APPROVED_FORMAT = "Phê duyệt, quyết định số {0} ngày {1}";
        public const string HISTORY_SENT_BACK_FORMAT = "Trả về xử lý tiếp: {0}";
        public const string AUDIT_APPROVE_FORMAT = "Phê duyệt đăng ký {0}, quyết định số {1}";
        public const string AUDIT_SEND_BACK_FORMAT = "Trả về xử lý tiếp đăng ký {0}";
        // Sự kiện PREMIS "accession" của hồ sơ đạt: vào kho theo quyết định phê duyệt (TT05 Đ25.3)
        public const string EVENT_APPROVED_FORMAT = "Phê duyệt thu nộp đăng ký {0}, quyết định số {1} ngày {2}";
        public const string DATE_FORMAT = "dd/MM/yyyy";
    }
}
