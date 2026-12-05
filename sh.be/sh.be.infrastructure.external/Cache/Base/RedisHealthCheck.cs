using Microsoft.Extensions.Diagnostics.HealthChecks;
using sh.be.shared.Constants.Cache;

namespace sh.be.infrastructure.external.Cache.Base
{
    public class RedisHealthCheck : IHealthCheck
    {
        private readonly RedisConnection _redisConnection;

        public RedisHealthCheck(RedisConnection redisConnection)
        {
            _redisConnection = redisConnection;
        }

        // Redis chỉ là thành phần phụ: lỗi thì báo Degraded để /health không coi cả API là hỏng
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            var database = _redisConnection.TryGetDatabase();
            if (database == null)
            {
                return HealthCheckResult.Degraded(RedisConst.HEALTH_CHECK_UNAVAILABLE_MESSAGE);
            }
            try
            {
                await database.PingAsync();
                return HealthCheckResult.Healthy();
            }
            catch (Exception ex)
            {
                _redisConnection.LogUnavailable(ex, "health check không gọi được Redis");
                return HealthCheckResult.Degraded(RedisConst.HEALTH_CHECK_UNAVAILABLE_MESSAGE);
            }
        }
    }
}
