using Hangfire;
using Hangfire.SqlServer;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Db;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace kho.be.infrastructure.external.BackgroundJob.Base
{
    public static class HangfireExtensions
    {
        // Hangfire lưu trong DB của kho (schema hangfire), không chung DB với web thi công để hai bên không tranh job của nhau
        public static IServiceCollection AddHangfireBackgroundJob(this IServiceCollection services, string connectionString, BackgroundJobSettings backgroundJobSettings)
        {
            services.AddHangfire(configuration => configuration
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UseFilter(new AutomaticRetryAttribute { Attempts = BackgroundJobConst.RETRY_ATTEMPTS, ExceptOn = [typeof(UserFriendlyException)] })
                .UseSqlServerStorage(connectionString, new SqlServerStorageOptions
                {
                    SchemaName = DbSchemas.Hangfire,
                }));
            if (backgroundJobSettings.Enabled)
            {
                services.AddHangfireServer(options =>
                {
                    options.Queues = [BackgroundJobConst.QUEUE_DEFAULT];
                    options.WorkerCount = backgroundJobSettings.WorkerCount;
                });
                services.AddHangfireServer(options =>
                {
                    options.ServerName = $"{Environment.MachineName}:{BackgroundJobConst.QUEUE_EXPORT}";
                    options.Queues = [BackgroundJobConst.QUEUE_EXPORT];
                    options.WorkerCount = backgroundJobSettings.ExportWorkerCount;
                });
                services.AddHangfireServer(options =>
                {
                    options.ServerName = $"{Environment.MachineName}:{BackgroundJobConst.QUEUE_IMPORT}";
                    options.Queues = [BackgroundJobConst.QUEUE_IMPORT];
                    // Nhập gói khoá theo đối tượng nên chạy song song không nhanh hơn; 1 worker để các job xếp hàng tuần tự
                    options.WorkerCount = BackgroundJobConst.IMPORT_WORKER_COUNT;
                });
            }
            return services;
        }

        public static IApplicationBuilder UseHangfireBackgroundJobDashboard(this IApplicationBuilder app, bool isReadOnly)
        {
            return app.UseHangfireDashboard(BackgroundJobConst.DASHBOARD_PATH, new DashboardOptions
            {
                Authorization = [new AnonymousDashboardAuthorizationFilter()],
                IsReadOnlyFunc = _ => isReadOnly,
            });
        }
    }
}
