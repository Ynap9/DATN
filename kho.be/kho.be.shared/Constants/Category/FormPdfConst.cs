using System.Globalization;

namespace kho.be.shared.Constants.Category
{
    // Thể thức trình bày theo NĐ 30/2020 Phụ lục I: A4, lề trên / dưới 20 mm, trái 30 mm, phải 15 mm, Times New Roman
    public static class FormPdfConst
    {
        public const string FONT_FAMILY = "Times New Roman";
        public const double MARGIN_TOP_MM = 20;
        public const double MARGIN_BOTTOM_MM = 20;
        public const double MARGIN_LEFT_MM = 30;
        // Lề phải lấy mức trên của NĐ 30/2020 (15–20 mm) để trang bớt lệch về bên phải
        public const double MARGIN_RIGHT_MM = 20;
        public const double PAGE_NUMBER_TOP_MM = 10;

        public const double AGENCY_SIZE = 12;
        public const double NATIONAL_SIZE = 12;
        public const double MOTTO_SIZE = 13;
        public const double TITLE_SIZE = 14;
        public const double BODY_SIZE = 13;
        public const double TABLE_SIZE = 12;
        public const double WIDE_TABLE_SIZE = 11;
        public const double RECIPIENT_TITLE_SIZE = 12;
        public const double RECIPIENT_SIZE = 11;

        public const double LINE_SPACING = 1.1;
        public const double PARAGRAPH_SPACING = 6;
        public const double FIRST_INDENT_MM = 10;
        public const double LINE_WIDTH = 0.5;
        public const double UNDERLINE_GAP = 8;
        // Đường kẻ dưới dòng chữ: mép dưới dòng còn sát chân chữ có dấu nên hạ thêm
        public const double UNDERLINE_OFFSET = 5;
        public const double CELL_PADDING = 4;
        public const double NARROW_COLUMN_WEIGHT = 1.2;
        // Khoảng trống ký tên giữa chức danh và họ tên
        public const double SIGNATURE_SPACE = 64;
        public const double HEADER_LEFT_RATIO = 0.43;

        public const double A4_WIDTH_MM = 210;
        public const double A4_HEIGHT_MM = 297;
        public const double POINTS_PER_INCH = 72;
        public const double MM_PER_INCH = 25.4;
        public const double TITLE_SPACING = 14;
        public const double AUTHORITY_SPACING = 12;
        // Khối ký hai bên chia đôi bề ngang
        public const double SIGNER_COLUMN_RATIO = 0.5;
        // Đường kẻ dưới trích yếu dài 1/2 dòng chữ (NĐ 30/2020: 1/3 đến 1/2)
        public const double SUMMARY_RULE_RATIO = 0.5;
        // Bảng đã có dữ liệu nhưng danh sách rỗng
        public const string EMPTY_TABLE_TEXT = "Không có";

        public const string NATIONAL_NAME = "CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM";
        public const string MOTTO = "Độc lập - Tự do - Hạnh phúc";
        public const string TT05_SIGN_NOTE = "(Ký và ghi rõ họ tên)";
        // Chữ theo TT16/2014 Phụ lục III
        public const string MINUTES_SIGN_NOTE = "(Ký tên và ghi rõ họ tên)";
        public const string MINUTES_CONFIRM_NOTE = "(chức vụ, chữ kí, họ tên, đóng dấu)";
        // Ô văn bản thật không có dữ liệu: in dòng chấm để điền tay sau khi in
        public const string FILL_DOTS = "…………………………………";
        public const string TT05_BASIS = "Căn cứ Thông tư số 05/2025/TT-BNV ngày 14 tháng 5 năm 2025 của Bộ trưởng Bộ Nội vụ quy định nghiệp vụ lưu trữ tài liệu lưu trữ số;";
        public const string ARCHIVE_LAW_BASIS = "Căn cứ Luật Lưu trữ ngày 21 tháng 6 năm 2024;";

        // Bản DOCX: Word đo khoảng cách bằng twip (1/20 điểm), dãn dòng 240 là dòng đơn; số trang là trường PAGE
        public const int TWIPS_PER_POINT = 20;
        public const int DOCX_SINGLE_LINE = 240;
        public const string DOCX_PAGE_FIELD = " PAGE ";
        public const string DOCX_CONTENT_TYPE = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

        public const string DATE_FORMAT = "dd/MM/yyyy";
        // Ngày ban hành (NĐ 30): ngày dưới 10 và tháng 1, 2 có số 0 đứng trước
        public const string ISSUE_DATE_FORMAT = "'ngày' dd 'tháng' MM 'năm' yyyy";
        public const string NUMBER_FORMAT = "#,##0.##";
        public static readonly CultureInfo CULTURE = CultureInfo.GetCultureInfo("vi-VN");
    }
}
