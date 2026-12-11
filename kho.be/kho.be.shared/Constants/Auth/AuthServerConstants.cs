namespace kho.be.shared.Constants.Auth
{
    public static class AuthServerConstants
    {
        public const string CONFIG_SECTION = "AuthServer";
        public const string TOKEN_ENDPOINT = "connect/token";
        public const string AUTHORIZATION_ENDPOINT = "/connect/authorize";
        public const string CALLBACK_PATH = "/auth/callback";

        /*// Client máy chủ của web thi công gọi sang kho (nộp gói), xác thực bằng client_credentials
        public const string SH_THI_CONG_CLIENT_ID = "sh-thi-cong";
        public const string SH_THI_CONG_DISPLAY_NAME = "Web thi công số hoá";*/

        // Khoá đối xứng vừa ký vừa mã hoá token (AES-256) nên phải đúng 32 byte
        public const int SECRET_KEY_BYTES = 32;
        public const string SECRET_KEY_MISSING_MESSAGE = "AuthServer:SecretKey (user-secrets) phải có đúng 32 byte UTF-8";
        public const string CLIENT_SECRET_MISSING_MESSAGE = "Thiếu AuthServer:Clients:{0}:Secret, chưa tạo client {0}";
        //public const string SH_THI_CONG_SECRET_MISSING_MESSAGE = "Thiếu AuthServer:Clients:ShThiCong:Secret, chưa tạo client sh-thi-cong";
        public const string REVOKED_TOKEN_MESSAGE = "Phiên đăng nhập đã bị thu hồi, vui lòng đăng nhập lại";
        public const string ACCOUNT_NOT_FOUND_MESSAGE = "Tài khoản không tồn tại";
        public const string ACCOUNT_LOCKED_MESSAGE = "Tài khoản đã bị khóa";
        public const string INVALID_PASSWORD_MESSAGE = "Mật khẩu không chính xác";
        public const string SESSION_EXPIRED_MESSAGE = "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại";
    }
}
