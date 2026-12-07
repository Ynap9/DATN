using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using sh.be.shared.Constants.BackgroundJob;
using sh.be.shared.Constants.Db;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Settings;

namespace sh.be.infrastructure.external.BackgroundJob.Base
{
    public static class HangfireExtensions
    {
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
                    // Import khoá theo cặp dự án + loại văn bản nên chạy song song không nhanh hơn; 1 worker để các job xếp hàng tuần tự.
                    options.WorkerCount = BackgroundJobConst.IMPORT_WORKER_COUNT;
                });
                // OCR cả dự án chạy hàng giờ: Hangfire.SqlServer 1.8 giữ job bằng invisibility trượt (heartbeat) nên job dài không bị lấy lại lần hai
                services.AddHangfireServer(options =>
                {
                    options.ServerName = $"{Environment.MachineName}:{BackgroundJobConst.QUEUE_AI_OCR}";
                    options.Queues = [BackgroundJobConst.QUEUE_AI_OCR];
                    options.WorkerCount = backgroundJobSettings.AiOcrWorkerCount;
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
