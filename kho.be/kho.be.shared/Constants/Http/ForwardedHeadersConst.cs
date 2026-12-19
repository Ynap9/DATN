namespace kho.be.shared.Constants.Http
{
    public static class ForwardedHeadersConst
    {
        // Proxy tin cậy (nginx, cân bằng tải) được ghi X-Forwarded-For: IP lẻ và dải CIDR, tách bằng ';'.
        // Để trống thì chỉ tin proxy chạy cùng máy (loopback) như mặc định của ASP.NET Core
        public const string KNOWN_PROXIES_KEY = "ForwardedHeaders:KnownProxies";
        public const string KNOWN_NETWORKS_KEY = "ForwardedHeaders:KnownNetworks";
        public const char LIST_SEPARATOR = ';';
    }
}
