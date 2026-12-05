namespace sh.be.shared.Constants.Cache
{
    public static class RedisConst
    {
        public const string CONNECTION_STRING_NAME = "Redis";
        public const string KEY_PREFIX = "sh:";

        public const int CONNECT_TIMEOUT_MILLISECONDS = 2000;
        public const int COMMAND_TIMEOUT_MILLISECONDS = 500;
        public const int CONNECT_RETRY = 3;
        public const int WARNING_LOG_INTERVAL_SECONDS = 60;

        public const string HEALTH_CHECK_NAME = "redis";
        public const string HEALTH_CHECK_UNAVAILABLE_MESSAGE = "Redis không kết nối được, các chức năng dùng Redis đang chạy chế độ dự phòng";
    }
}
