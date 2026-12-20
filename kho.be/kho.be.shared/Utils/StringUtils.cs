namespace kho.be.shared.Utils
{
    public static class StringUtils
    {
        // Cắt chuỗi cho vừa độ dài cột
        // Cắt khoảng trắng hai đầu, chuỗi rỗng thành null
        public static string? TrimToNull(string? value)
        {
            var trimmed = value?.Trim();
            return String.IsNullOrEmpty(trimmed) ? null : trimmed;
        }

        public static string Truncate(string value, int maxLength)
        {
            return value.Length > maxLength ? value[..maxLength] : value;
        }
    }
}
