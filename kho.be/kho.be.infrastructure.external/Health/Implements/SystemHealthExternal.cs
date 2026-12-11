using Microsoft.Extensions.Diagnostics.HealthChecks;
using kho.be.applications.Base.Dtos.Health;
using kho.be.applications.Base.Interfaces.External.Health;
using kho.be.shared.Constants.Core;

namespace kho.be.infrastructure.external.Health.Implements
{
    public sealed class SystemHealthExternal : ISystemHealthExternal
    {
        private readonly HealthCheckService _healthCheckService;
        private readonly TimeProvider _timeProvider;
        private readonly SemaphoreSlim _checkLock = new(1, 1);
        private SystemHealthDto? _lastResult;

        public SystemHealthExternal(HealthCheckService healthCheckService, TimeProvider timeProvider)
        {
            _healthCheckService = healthCheckService;
            _timeProvider = timeProvider;
        }

        // Chạy mọi health check đã đăng ký (song song, mỗi check có giới hạn thời gian riêng). API công khai nên đệm kết quả vài giây
        // và chỉ cho một lượt kiểm chạy một lúc, để gọi dồn dập không dồn tải xuống DB / MinIO
        public async Task<SystemHealthDto> CheckAsync()
        {
            var cacheLifetime = TimeSpan.FromSeconds(SystemHealthConst.RESULT_CACHE_SECONDS);
            if (_lastResult != null && _timeProvider.GetUtcNow() - _lastResult.CheckedAt < cacheLifetime)
            {
                return _lastResult;
            }
            await _checkLock.WaitAsync();
            try
            {
                if (_lastResult != null && _timeProvider.GetUtcNow() - _lastResult.CheckedAt < cacheLifetime)
                {
                    return _lastResult;
                }
                var report = await _healthCheckService.CheckHealthAsync();
                _lastResult = new SystemHealthDto
                {
                    Status = report.Status.ToString(),
                    CheckedAt = _timeProvider.GetUtcNow(),
                    TotalDurationMs = (long)report.TotalDuration.TotalMilliseconds,
                    // Hết giờ thì thư viện ghi câu tiếng Anh vào Description; đổi sang câu của hệ thống, không đưa chi tiết lỗi ra API công khai
                    Components = report.Entries.Select(entry => new SystemHealthComponentDto
                    {
                        Name = entry.Key,
                        Status = entry.Value.Status.ToString(),
                        DurationMs = (long)entry.Value.Duration.TotalMilliseconds,
                        Description = entry.Value.Exception is OperationCanceledException or TimeoutException
                            ? SystemHealthConst.CHECK_TIMEOUT_MESSAGE
                            : entry.Value.Description,
                    }).ToList(),
                };
                return _lastResult;
            }
            finally
            {
                _checkLock.Release();
            }
        }
    }
}
