using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Core;

namespace sh.be.infrastructure.data.Base
{
    public class SqlServerHealthCheck : IHealthCheck
    {
        private readonly ShDbContext _dbContext;

        public SqlServerHealthCheck(ShDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        // Không có DB thì không chức năng nào chạy được: lỗi trả về mức FailureStatus của đăng ký (Unhealthy) để /health trả 503
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                return await _dbContext.Database.CanConnectAsync(cancellationToken)
                    ? HealthCheckResult.Healthy()
                    : new HealthCheckResult(context.Registration.FailureStatus, SystemHealthConst.DATABASE_UNAVAILABLE_MESSAGE);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return new HealthCheckResult(context.Registration.FailureStatus, SystemHealthConst.DATABASE_UNAVAILABLE_MESSAGE, ex);
            }
        }
    }
}
