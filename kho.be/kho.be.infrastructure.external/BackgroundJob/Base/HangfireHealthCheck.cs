using Microsoft.Extensions.Diagnostics.HealthChecks;
using kho.be.applications.Base.Interfaces.External.BackgroundJob;
using kho.be.shared.Constants.Core;

namespace kho.be.infrastructure.external.BackgroundJob.Base
{
    public class HangfireHealthCheck : IHealthCheck
    {
        private readonly IBackgroundJobExternal _backgroundJobExternal;

        public HangfireHealthCheck(IBackgroundJobExternal backgroundJobExternal)
        {
            _backgroundJobExternal = backgroundJobExternal;
        }

        // Không có server Hangfire nào báo nhịp thì tác vụ nền nằm chờ trong hàng đợi, API vẫn chạy nên báo mức FailureStatus của đăng ký (Degraded)
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            var connection = _backgroundJobExternal.CheckConnection();
            if (!connection.IsConnected)
            {
                return Task.FromResult(new HealthCheckResult(context.Registration.FailureStatus, SystemHealthConst.BACKGROUND_JOB_UNAVAILABLE_MESSAGE));
            }
            if (connection.ServerCount == 0)
            {
                return Task.FromResult(new HealthCheckResult(context.Registration.FailureStatus, SystemHealthConst.BACKGROUND_JOB_NO_SERVER_MESSAGE));
            }
            return Task.FromResult(HealthCheckResult.Healthy());
        }
    }
}
