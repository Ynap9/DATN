using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using System.Globalization;

namespace kho.be.applications.Module.Archive.Implements
{
    // Định dạng dùng chung của nhật ký / biên bản sao lưu và sự cố
    internal static class BackupFormat
    {
        public static string Bytes(long? bytes)
        {
            if (bytes == null)
            {
                return BackupConst.EMPTY_TEXT;
            }
            double value = bytes.Value;
            var unit = 0;
            while (value >= 1024 && unit < BackupConst.BYTE_UNITS.Length - 1)
            {
                value /= 1024;
                unit++;
            }
            return String.Format(CultureInfo.InvariantCulture, "{0:0.##} {1}", value, BackupConst.BYTE_UNITS[unit]);
        }

        public static string DateTime(DateTime? date) =>
            date?.ToString(BackupConst.DATE_TIME_FORMAT, CultureInfo.InvariantCulture) ?? BackupConst.EMPTY_TEXT;

        public static string Range(DateTime? from, DateTime? to) => String.Format(BackupConst.TIME_RANGE_FORMAT, DateTime(from), DateTime(to));

        public static string FileDate(DateTime date) => date.ToString(BackupConst.FILE_DATE_FORMAT, CultureInfo.InvariantCulture);

        // Họ tên (trống thì tên đăng nhập) theo Id; Id không thấy (job, tài khoản đã xoá cứng) trả "Hệ thống"
        public static Dictionary<string, string> UserNames(KhoDbContext khoDbContext, IEnumerable<string?> userIds)
        {
            var ids = userIds.Where(id => !String.IsNullOrEmpty(id)).Select(id => id!).Distinct().ToList();
            return khoDbContext.Users.Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.FullName, u.UserName }).ToList()
                .ToDictionary(u => u.Id, u => String.IsNullOrEmpty(u.FullName) ? u.UserName ?? String.Empty : u.FullName);
        }

        public static string NameOf(Dictionary<string, string> names, string? userId) =>
            userId != null && names.TryGetValue(userId, out var name) ? name : BackupConst.SYSTEM_NAME;

        public static string Limit(string? value, int maxLength) =>
            value == null ? String.Empty : value.Length > maxLength ? value[..maxLength] : value;

        public static string? Clean(string? value) => String.IsNullOrWhiteSpace(value) ? null : value.Trim();

        // Ô biểu mẫu bỏ trống in "{{TenTruong}}" (cho màn sửa mẫu) nên biên bản thật in dấu gạch thay chỗ trống
        public static string OrEmpty(string? value) => String.IsNullOrWhiteSpace(value) ? BackupConst.EMPTY_TEXT : value;
    }
}
