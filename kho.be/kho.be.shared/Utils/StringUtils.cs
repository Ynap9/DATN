namespace kho.be.shared.Utils
{
    public static class StringUtils
    {
        // Cắt chuỗi cho vừa độ dài cột
        public static string Truncate(string value, int maxLength)
        {
            return value.Length > maxLength ? value[..maxLength] : value;
        }
    }
}
