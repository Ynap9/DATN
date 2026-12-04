namespace sh.be.shared.Constants.DigitalSignature
{
    public static class TemplateConst
    {
        public const string DEFAULT_ARCHIVE_NAME = "Ký số TT05";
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
        public static readonly IReadOnlyList<int> KINDS = [KIND_ARCHIVE, KIND_STANDARD];

        public const int ARCHIVE_SIGNATURE_PAGE = 1;
        public const double ARCHIVE_SIGNATURE_X_RATIO = 0.55;
        public const double ARCHIVE_SIGNATURE_Y_RATIO = 0.03;
        public const double ARCHIVE_SIGNATURE_WIDTH_RATIO = 0.4;
        public const double ARCHIVE_SIGNATURE_HEIGHT_RATIO = 0.06;

        public const string COLOR_PATTERN = "^#[0-9A-Fa-f]{6}$";

        public const string IMAGE_OBJECT_KEY_PREFIX = "digital-signature/template";
        public const string STAMP_IMAGE_NAME = "stamp";
        public const string WET_SIGNATURE_IMAGE_NAME = "wet-signature";
        public static readonly IReadOnlyList<string> IMAGE_EXTENSIONS = [".png", ".jpg", ".jpeg"];
        public const long MAX_IMAGE_BYTES = 5 * 1024 * 1024;
        public static ReadOnlySpan<byte> PNG_SIGNATURE => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    }
}
