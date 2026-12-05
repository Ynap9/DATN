using Microsoft.Extensions.Logging;
using sh.be.shared.Constants.Cache;
using StackExchange.Redis;

namespace sh.be.infrastructure.external.Cache.Base
{
    public sealed class RedisConnection : IDisposable
    {
        private readonly string? _connectionString;
        private readonly ILogger<RedisConnection> _logger;
        private readonly Lazy<ConnectionMultiplexer?> _multiplexer;
        private long _lastWarningTicks;

        public RedisConnection(string? connectionString, ILogger<RedisConnection> logger)
        {
            _connectionString = String.IsNullOrWhiteSpace(connectionString) ? null : connectionString;
            _logger = logger;
            _multiplexer = new Lazy<ConnectionMultiplexer?>(Connect, LazyThreadSafetyMode.ExecutionAndPublication);
        }

        public bool IsConfigured => _connectionString != null;

        public bool IsConnected => IsConfigured && _multiplexer.Value?.IsConnected == true;

        // Trả null khi chưa cấu hình hoặc Redis đang mất kết nối để nơi gọi chuyển sang chế độ dự phòng thay vì ném lỗi
        public IDatabase? TryGetDatabase()
        {
            if (!IsConnected)
            {
                return null;
            }
            return _multiplexer.Value!.GetDatabase();
        }

        // Pub/sub và quét khoá cần tới multiplexer; trả null trong cùng điều kiện với TryGetDatabase
        public IConnectionMultiplexer? TryGetMultiplexer()
        {
            return IsConnected ? _multiplexer.Value : null;
        }

        // Ghi cảnh báo Redis lỗi tối đa một lần mỗi khoảng thời gian để không ngập log khi Redis sập lâu
        public void LogUnavailable(Exception? exception, string message)
        {
            var nowTicks = DateTime.UtcNow.Ticks;
            var lastTicks = Interlocked.Read(ref _lastWarningTicks);
            if (nowTicks - lastTicks < TimeSpan.FromSeconds(RedisConst.WARNING_LOG_INTERVAL_SECONDS).Ticks
                || Interlocked.CompareExchange(ref _lastWarningTicks, nowTicks, lastTicks) != lastTicks)
            {
                return;
            }
            _logger.LogWarning(exception, "Redis: {Message}", message);
        }

        public void Dispose()
        {
            if (_multiplexer.IsValueCreated)
            {
                _multiplexer.Value?.Dispose();
            }
        }

        // AbortOnConnectFail = false: Redis chưa lên lúc khởi động thì ứng dụng vẫn chạy, multiplexer tự nối lại ở nền
        private ConnectionMultiplexer? Connect()
        {
            if (_connectionString == null)
            {
                return null;
            }
            try
            {
                var options = ConfigurationOptions.Parse(_connectionString);
                options.AbortOnConnectFail = false;
                options.ConnectTimeout = RedisConst.CONNECT_TIMEOUT_MILLISECONDS;
                options.SyncTimeout = RedisConst.COMMAND_TIMEOUT_MILLISECONDS;
                options.AsyncTimeout = RedisConst.COMMAND_TIMEOUT_MILLISECONDS;
                options.ConnectRetry = RedisConst.CONNECT_RETRY;

                var multiplexer = ConnectionMultiplexer.Connect(options);
                multiplexer.ConnectionFailed += (_, args) => LogUnavailable(args.Exception, $"mất kết nối ({args.FailureType})");
                multiplexer.ConnectionRestored += (_, _) => _logger.LogInformation("Redis: đã kết nối lại");
                if (!multiplexer.IsConnected)
                {
                    LogUnavailable(null, "chưa kết nối được, sẽ tự nối lại");
                }
                return multiplexer;
            }
            catch (Exception ex)
            {
                LogUnavailable(ex, "chuỗi kết nối không hợp lệ hoặc không khởi tạo được");
                return null;
            }
        }
    }
}
