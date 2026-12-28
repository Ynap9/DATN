namespace kho.be.shared.Constants.Core
{
    public static class SystemHealthConst
    {
        public const string DATABASE_CHECK_NAME = "database";
        public const string STORAGE_CHECK_NAME = "minio";
        public const string BACKGROUND_JOB_CHECK_NAME = "hangfire";
        public const string SEARCH_CHECK_NAME = "opensearch";

        public const string HEALTH_PATH = "/health";
        public const int CHECK_TIMEOUT_SECONDS = 3;
        public const int RESULT_CACHE_SECONDS = 10;

        public const string DATABASE_UNAVAILABLE_MESSAGE = "Không kết nối được cơ sở dữ liệu";
        public const string STORAGE_UNAVAILABLE_MESSAGE = "Không truy cập được kho file hoặc bucket không tồn tại";
        public const string BACKGROUND_JOB_UNAVAILABLE_MESSAGE = "Không đọc được trạng thái tác vụ nền";
        public const string BACKGROUND_JOB_NO_SERVER_MESSAGE = "Không có server tác vụ nền nào đang chạy";
        public const string SEARCH_UNAVAILABLE_MESSAGE = "Không kết nối được máy chủ tìm kiếm";
        public const string SEARCH_NOT_CONFIGURED_MESSAGE = "Chưa cấu hình máy chủ tìm kiếm";
        public const string CHECK_TIMEOUT_MESSAGE = "Quá thời gian kiểm";
    }
}
