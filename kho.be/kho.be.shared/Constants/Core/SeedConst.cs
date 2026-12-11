namespace kho.be.shared.Constants.Core
{
    public static class SeedConst
    {
        public const string ADMIN_CONFIG_SECTION = "Seed:Admin";
        public const string ADMIN_CONFIG_MISSING_MESSAGE = "Thiếu cấu hình Seed:Admin:UserName / Email / Password (đặt trong user-secrets) để tạo tài khoản quản trị khởi tạo";
        public const string ADMIN_CREATE_FAILED_MESSAGE = "Không tạo được tài khoản quản trị khởi tạo: {0}";
        public const string ROLE_MISSING_MESSAGE = "Chưa có vai trò {0}, seed vai trò phải chạy trước";
        public const string ADMIN_FULL_NAME = "Quản trị hệ thống";
    }
}
