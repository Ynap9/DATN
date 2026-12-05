using sh.be.shared.Constants.Cache;

namespace sh.be.shared.Constants.Auth
{
    public static class TokenRevocationConst
    {
        public const string TOKEN_KEY_PREFIX = RedisConst.KEY_PREFIX + "auth:revoked-token:";
        public const string USER_KEY_PREFIX = RedisConst.KEY_PREFIX + "auth:revoked-user:";
        public const string KEY_PATTERN = RedisConst.KEY_PREFIX + "auth:revoked-*";
        public const string CHANNEL = RedisConst.KEY_PREFIX + "auth:revocation";

        public const char MESSAGE_SEPARATOR = '|';
        public const string MESSAGE_TYPE_TOKEN = "token";
        public const string MESSAGE_TYPE_USER = "user";

        public const int ACCESS_TOKEN_LIFETIME_SECONDS = 3600;
        public const int USER_CUTOFF_TTL_MARGIN_SECONDS = 300;
        public const int SYNC_INTERVAL_MINUTES = 5;
        public const int SCAN_PAGE_SIZE = 500;

        public const string REVOKED_TOKEN_MESSAGE = "Token đã bị thu hồi";
        public const string REDIS_WRITE_FAILED_MESSAGE = "không ghi được thu hồi token, chỉ có hiệu lực trên instance này";
        public const string REDIS_SYNC_FAILED_MESSAGE = "không đồng bộ được danh sách thu hồi token, đang dùng bản sao trong RAM";
    }
}
