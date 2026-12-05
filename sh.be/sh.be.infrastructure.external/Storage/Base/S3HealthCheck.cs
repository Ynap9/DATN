using Microsoft.Extensions.Diagnostics.HealthChecks;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.shared.Constants.Core;

namespace sh.be.infrastructure.external.Storage.Base
{
    public class S3HealthCheck : IHealthCheck
    {
        private readonly IFileStorageExternal _fileStorageExternal;

        public S3HealthCheck(IFileStorageExternal fileStorageExternal)
        {
            _fileStorageExternal = fileStorageExternal;
        }

        // Kho file lỗi chỉ chặn tải lên / tải xuống / đóng gói, các chức năng khác vẫn chạy nên báo mức FailureStatus của đăng ký (Degraded)
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                await _fileStorageExternal.CheckBucketAsync(cancellationToken);
                return HealthCheckResult.Healthy();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return new HealthCheckResult(context.Registration.FailureStatus, SystemHealthConst.STORAGE_UNAVAILABLE_MESSAGE, ex);
            }
        }
    }
}
