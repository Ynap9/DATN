using Microsoft.Extensions.Diagnostics.HealthChecks;
using sh.be.applications.Base.Interfaces.External.Ai;
using sh.be.shared.Constants.Core;

namespace sh.be.infrastructure.external.Ai.Base
{
    public class AiOcrHealthCheck : IHealthCheck
    {
        private readonly IAiOcrExternal _aiOcrExternal;

        public AiOcrHealthCheck(IAiOcrExternal aiOcrExternal)
        {
            _aiOcrExternal = aiOcrExternal;
        }

        // sh.ai tắt chỉ chặn OCR, các chức năng khác vẫn chạy nên báo mức FailureStatus của đăng ký (Degraded)
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                await _aiOcrExternal.CheckHealthAsync(cancellationToken);
                return HealthCheckResult.Healthy();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return new HealthCheckResult(context.Registration.FailureStatus, SystemHealthConst.AI_OCR_UNAVAILABLE_MESSAGE, ex);
            }
        }
    }
}
