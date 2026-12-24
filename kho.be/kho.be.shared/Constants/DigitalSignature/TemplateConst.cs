namespace kho.be.shared.Constants.DigitalSignature
{
    public static class TemplateConst
    {
        public const string DEFAULT_ARCHIVE_NAME = "Ký số TT05";
        public const string DEFAULT_COPY_NAME = "Bản sao có xác thực";
        public const string DEFAULT_COPY_DESCRIPTION = "Chữ ký số thể hiện bằng chữ BẢN SAO theo Thông tư 05/2025/TT-BNV Điều 41";
        public const string DEFAULT_ARCHIVE_DESCRIPTION = "Mẫu ký tài liệu lưu trữ theo Thông tư 05/2025/TT-BNV";

        public const int DEFAULT_INTENSITY = 140;
        public const int MIN_INTENSITY = 40;
        public const int MAX_INTENSITY = 250;

        public const int DEFAULT_STROKE_WIDTH = 100;
        public const int MIN_STROKE_WIDTH = 0;
        public const int MAX_STROKE_WIDTH = 200;

        public const string DEFAULT_DIGITAL_SIGNATURE_COLOR = "#000000";
        public const string DEFAULT_DIGITAL_SIGNATURE_FONT = "Times New Roman";
        public const double DEFAULT_DIGITAL_SIGNATURE_FONT_SIZE = 10;
        public const double MIN_DIGITAL_SIGNATURE_FONT_SIZE = 6;
        public const double MAX_DIGITAL_SIGNATURE_FONT_SIZE = 24;

        public static readonly IReadOnlyList<string> DIGITAL_SIGNATURE_FONTS = [DEFAULT_DIGITAL_SIGNATURE_FONT, "Arial", "Verdana", "Georgia", "Courier New"];

        public const int KIND_ARCHIVE = 1;
        public const int KIND_STANDARD = 2;
        // Bản sao có xác thực: chữ ký số hiện bằng chữ "BẢN SAO" (TT05 Đ41.2)
        public const int KIND_COPY = 3;
        public static readonly IReadOnlyList<int> KINDS = [KIND_ARCHIVE, KIND_STANDARD, KIND_COPY];
        // Kiểu có vị trí và chữ của chữ ký số do thông tư quy định, người dùng không đổi được
        public static readonly IReadOnlyList<int> FIXED_SIGNATURE_KINDS = [KIND_ARCHIVE, KIND_COPY];

        public const int ARCHIVE_SIGNATURE_PAGE = 1;
        // Khối 170 x 30 pt sát góc trên bên phải, chừa lề 8 pt, đo trên trang A4 tham chiếu
        public const double ARCHIVE_SIGNATURE_X_RATIO = (PdfSigningConst.REFERENCE_PAGE_WIDTH - ARCHIVE_SIGNATURE_MARGIN - ARCHIVE_SIGNATURE_WIDTH) / PdfSigningConst.REFERENCE_PAGE_WIDTH;
        public const double ARCHIVE_SIGNATURE_Y_RATIO = ARCHIVE_SIGNATURE_MARGIN / PdfSigningConst.REFERENCE_PAGE_HEIGHT;
        public const double ARCHIVE_SIGNATURE_WIDTH_RATIO = ARCHIVE_SIGNATURE_WIDTH / PdfSigningConst.REFERENCE_PAGE_WIDTH;
        public const double ARCHIVE_SIGNATURE_HEIGHT_RATIO = ARCHIVE_SIGNATURE_HEIGHT / PdfSigningConst.REFERENCE_PAGE_HEIGHT;
        // Chữ "BẢN SAO" nằm ngay dưới khối chữ ký của bản gốc để không đè lên nhau
        public const double COPY_SIGNATURE_X_RATIO = (PdfSigningConst.REFERENCE_PAGE_WIDTH - ARCHIVE_SIGNATURE_MARGIN - COPY_SIGNATURE_WIDTH) / PdfSigningConst.REFERENCE_PAGE_WIDTH;
        public const double COPY_SIGNATURE_Y_RATIO = COPY_SIGNATURE_TOP / PdfSigningConst.REFERENCE_PAGE_HEIGHT;
        public const double COPY_SIGNATURE_WIDTH_RATIO = COPY_SIGNATURE_WIDTH / PdfSigningConst.REFERENCE_PAGE_WIDTH;
        public const double COPY_SIGNATURE_HEIGHT_RATIO = COPY_SIGNATURE_HEIGHT / PdfSigningConst.REFERENCE_PAGE_HEIGHT;
        public const double COPY_SIGNATURE_TOP = ARCHIVE_SIGNATURE_MARGIN + ARCHIVE_SIGNATURE_HEIGHT;
        private const double COPY_SIGNATURE_WIDTH = 60;
        private const double COPY_SIGNATURE_HEIGHT = 16;
        private const double ARCHIVE_SIGNATURE_MARGIN = 8;
        private const double ARCHIVE_SIGNATURE_WIDTH = 170;
        private const double ARCHIVE_SIGNATURE_HEIGHT = 30;

        public const string COLOR_PATTERN = "^#[0-9A-Fa-f]{6}$";

        public const string IMAGE_OBJECT_KEY_PREFIX = "digital-signature/template";
        public const string STAMP_IMAGE_NAME = "stamp";
        public const string WET_SIGNATURE_IMAGE_NAME = "wet-signature";
        public static readonly IReadOnlyList<string> IMAGE_EXTENSIONS = [".png", ".jpg", ".jpeg"];
        public const long MAX_IMAGE_BYTES = 5 * 1024 * 1024;
        // Ảnh dấu / chữ ký tay lưu riêng tư, màn cấu hình xem qua link ký sẵn có hạn
        public const int IMAGE_URL_MINUTES = 60;
        public static ReadOnlySpan<byte> PNG_SIGNATURE => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    }
}
