using Microsoft.Extensions.Diagnostics.HealthChecks;
using kho.be.applications.Base.Interfaces.External.Search;
using kho.be.shared.Constants.Core;

namespace kho.be.infrastructure.external.Search.Base
{
    public class OpenSearchHealthCheck : IHealthCheck
    {
        private readonly ISearchExternal _searchExternal;

        public OpenSearchHealthCheck(ISearchExternal searchExternal)
        {
            _searchExternal = searchExternal;
        }

        // OpenSearch lỗi chỉ làm ngừng tìm trong nội dung, tìm theo mã / tiêu đề vẫn chạy nên báo mức FailureStatus của đăng ký (Degraded)
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            if (!_searchExternal.IsConfigured)
            {
                return Task.FromResult(new HealthCheckResult(context.Registration.FailureStatus, SystemHealthConst.SEARCH_NOT_CONFIGURED_MESSAGE));
            }
            try
            {
                _searchExternal.Check();
                return Task.FromResult(HealthCheckResult.Healthy());
            }
            catch (Exception ex)
            {
                return Task.FromResult(new HealthCheckResult(context.Registration.FailureStatus, SystemHealthConst.SEARCH_UNAVAILABLE_MESSAGE, ex));
            }
        }
    }
}
