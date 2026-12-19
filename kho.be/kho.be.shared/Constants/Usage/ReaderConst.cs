namespace kho.be.shared.Constants.Usage
{
    // Đối tượng độc giả theo NĐ 113 Đ19, hai trục riêng; khoanh vùng null = cả hai giá trị của trục
    public static class ReaderConst
    {
        public const int NATIONALITY_DOMESTIC = 1;
        public const int NATIONALITY_FOREIGN = 2;
        public const int ORGANIZATION_INTERNAL = 1;
        public const int ORGANIZATION_EXTERNAL = 2;

        public static readonly IReadOnlyDictionary<int, string> NATIONALITY_NAMES = new Dictionary<int, string>
        {
            [NATIONALITY_DOMESTIC] = "Trong nước",
            [NATIONALITY_FOREIGN] = "Nước ngoài",
        };

        public static readonly IReadOnlyDictionary<int, string> ORGANIZATION_NAMES = new Dictionary<int, string>
        {
            [ORGANIZATION_INTERNAL] = "Nội bộ",
            [ORGANIZATION_EXTERNAL] = "Bên ngoài",
        };

        public const string SCOPE_ALL_NAME = "Cả hai";
    }
}
