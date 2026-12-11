using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace kho.be.infrastructure.data.Base
{
    public class SqlServerHealthCheck : IHealthCheck
    {
        private readonly KhoDbContext _dbContext;

        public SqlServerHealthCheck(KhoDbContext dbContext)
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
