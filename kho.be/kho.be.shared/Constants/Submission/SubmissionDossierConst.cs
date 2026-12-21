namespace kho.be.shared.Constants.Submission
{
    // Hồ sơ quá trình thu nộp (TT05 Đ25.5d): trang tổng hợp một đăng ký Hoàn thành + ZIP tải về
    public static class SubmissionDossierConst
    {
        public const int FILE_GROUP_MINUTES = 1;
        public const int FILE_GROUP_REQUEST_LETTER = 2;
        public const int FILE_GROUP_ATTACHMENT = 3;
        public const int FILE_GROUP_CATALOG = 4;
        public const int FILE_GROUP_REPORT = 5;
        public static readonly IReadOnlyDictionary<int, string> FILE_GROUP_NAMES = new Dictionary<int, string>
        {
            { FILE_GROUP_MINUTES, "Văn bản phê duyệt" },
            { FILE_GROUP_REQUEST_LETTER, "Văn bản đề nghị" },
            { FILE_GROUP_ATTACHMENT, "Tài liệu kèm theo" },
            { FILE_GROUP_CATALOG, "Mục lục đăng ký" },
            { FILE_GROUP_REPORT, "Báo cáo kết quả xử lý nghiệp vụ" },
        };
        // Thư mục trong ZIP theo nhóm tệp, mục lục đặt ở gốc
        public static readonly IReadOnlyDictionary<int, string> ZIP_FOLDERS = new Dictionary<int, string>
        {
            { FILE_GROUP_MINUTES, "01_VanBanPheDuyet" },
            { FILE_GROUP_REQUEST_LETTER, "02_VanBanDeNghi" },
            { FILE_GROUP_ATTACHMENT, "03_TaiLieuKemTheo" },
            { FILE_GROUP_CATALOG, "04_MucLucDangKy" },
            { FILE_GROUP_REPORT, "05_BaoCaoXuLy" },
        };
        public const string ZIP_ENTRY_FORMAT = "{0}/{1}";
        public const string INDEX_FILE_NAME = "00_MucLuc.pdf";
        public const string ZIP_FILE_NAME_FORMAT = "HoSoQuaTrinh_{0}.zip";
        public const string ZIP_OBJECT_KEY_FORMAT = "submission/registration/{0}/process/{1}.zip";
        public const string ZIP_EXCLUSIVE_KEY_FORMAT = "SUBMISSION_PROCESS_ZIP:{0}";
        public const string ZIP_CONTENT_TYPE = "application/zip";
        public const int ZIP_BUFFER_BYTES = 81920;
        public const string ZIP_FAILED_MESSAGE = "Nén hồ sơ quá trình bị lỗi, bấm tạo lại";
        public const int ZIP_STATUS_NONE = 0;
        public const int ZIP_STATUS_WAITING = 1;
        public const int ZIP_STATUS_RUNNING = 2;
        public const int ZIP_STATUS_READY = 3;
        public const int ZIP_STATUS_FAILED = 4;
        public static readonly IReadOnlyDictionary<int, string> ZIP_STATUS_NAMES = new Dictionary<int, string>
        {
            { ZIP_STATUS_NONE, "Chưa tạo" },
            { ZIP_STATUS_WAITING, "Chờ nén" },
            { ZIP_STATUS_RUNNING, "Đang nén" },
            { ZIP_STATUS_READY, "Sẵn sàng tải" },
            { ZIP_STATUS_FAILED, "Lỗi" },
        };

        // Bản của văn bản phê duyệt đưa vào hồ sơ: bản đã ký đầy đủ nhất đang có
        public const string VERSION_AGENCY_SIGNED = "Hai bên đã ký";
        public const string VERSION_ARCHIVE_SIGNED = "Lưu trữ đã ký";
        public const string VERSION_GENERATED = "Bản chưa ký";
        public const string VERSION_NOT_GENERATED = "Chưa sinh";

        // Các bước xử lý: lịch sử trạng thái kèm ghi chú, thêm mốc ký văn bản
        public const string STEP_NOTE_FORMAT = "{0}: {1}";
        public const string STEP_ARCHIVE_SIGNED_FORMAT = "Lưu trữ ký {0}";
        public const string STEP_AGENCY_SIGNED_FORMAT = "Cơ quan nộp ký {0}";
        public const string FILE_CONTENT_TYPE = "application/octet-stream";

        // PDF mục lục: bảng tệp, trang sau là diễn biến xử lý
        public const string INDEX_TITLE = "MỤC LỤC HỒ SƠ QUÁ TRÌNH THU NỘP";
        public const string INDEX_SUBTITLE_FORMAT = "Đăng ký {0} - {1}";
        public static readonly IReadOnlyList<string> INDEX_COLUMNS = ["Số TT", "Nhóm", "Tên tài liệu", "Tệp trong ZIP", "Ghi chú"];
        public static readonly IReadOnlyList<double> INDEX_WEIGHTS = [0.8, 2.2, 3.6, 4.2, 1.8];
        public const string HISTORY_TITLE = "DIỄN BIẾN XỬ LÝ ĐĂNG KÝ";
        public static readonly IReadOnlyList<string> HISTORY_COLUMNS = ["Số TT", "Thời gian", "Trạng thái", "Người thực hiện", "Ghi chú"];
        public static readonly IReadOnlyList<double> HISTORY_WEIGHTS = [0.8, 2.2, 3, 2.6, 4];
        public const string HISTORY_STATUS_FORMAT = "{0} → {1}";
        public const string DATE_TIME_FORMAT = "dd/MM/yyyy HH:mm";
        public const string EMPTY_TEXT = "Không có";

        // Báo cáo kết quả thu nộp cho cơ quan quản lý nhà nước (TT05 Đ25.5c): chuông + mail, link mở chi tiết đăng ký trên app kho
        public const string REPORT_LINK_FORMAT = "{0}/kho/submission/registration/{1}";
        public const string REPORT_SUMMARY_FORMAT = "{0}, quyết định số {1} ngày {2}, {3} hồ sơ vào kho, {4} hồ sơ không đạt";
        public const string REPORT_MAIL_SUBJECT_FORMAT = "Báo cáo kết quả thu nộp đăng ký {0}";
        public const string REPORT_MAIL_BODY_FORMAT = "<p>Kho lưu trữ gửi báo cáo kết quả thu nộp đăng ký <b>{0}</b> của {1}.</p>"
            + "<p>Quyết định phê duyệt số {2} ngày {3}: {4} hồ sơ vào kho, {5} hồ sơ không đạt.</p>"
            + "<p>Xem hồ sơ quá trình thu nộp: <a href=\"{6}\">{6}</a></p>";
        public const string AUDIT_REPORT_FORMAT = "Gửi báo cáo kết quả thu nộp đăng ký {0} cho cơ quan quản lý nhà nước";
        public const string DATE_FORMAT = "dd/MM/yyyy";
    }
}
