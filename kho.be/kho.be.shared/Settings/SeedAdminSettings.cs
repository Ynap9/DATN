namespace kho.be.shared.Settings
{
    // Tài khoản quản trị khởi tạo, đọc từ Seed:Admin trong user-secrets; không để mật khẩu trong code hay appsettings
    public class SeedAdminSettings
    {
        public string UserName { get; set; } = String.Empty;
        public string Email { get; set; } = String.Empty;
        public string Password { get; set; } = String.Empty;
    }
}
