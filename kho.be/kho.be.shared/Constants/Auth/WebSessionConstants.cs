namespace kho.be.shared.Constants.Auth
{
    public static class WebSessionConstants
    {
        public const string WEB_CLIENT_ID = "client-web";
        // Tên cookie riêng của kho: cookie localhost không tách theo cổng, trùng tên với web thi công thì hai web đăng xuất lẫn nhau
        public const string ACCESS_TOKEN_COOKIE = "kho_access_token";
        public const string REFRESH_TOKEN_COOKIE = "kho_refresh_token";
        public const string REFRESH_TOKEN_COOKIE_PATH = "/connect";
        public const int ACCESS_TOKEN_MINUTES = 30;
        public const int REFRESH_TOKEN_COOKIE_DAYS = 14;
    }
}
