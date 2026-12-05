using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using sh.be.shared.Constants.Cache;

namespace sh.be.infrastructure.external.Cache.Base
{
    public static class RedisExtensions
    {
        // Chuỗi kết nối rỗng thì vẫn đăng ký kết nối (ở trạng thái chưa cấu hình) và bỏ qua health check, ứng dụng chạy như khi chưa có Redis
        public static IServiceCollection AddRedisCache(this IServiceCollection services, string? connectionString)
        {
            services.AddSingleton(serviceProvider => new RedisConnection(connectionString, serviceProvider.GetRequiredService<ILogger<RedisConnection>>()));
            if (!String.IsNullOrWhiteSpace(connectionString))
            {
                services.AddHealthChecks().AddCheck<RedisHealthCheck>(RedisConst.HEALTH_CHECK_NAME, HealthStatus.Degraded);
            }
            return services;
        }
    }
}
