using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageInfo
{
    public class ApproveUsageInfoResultResultDto
    {
        public int Status { get; set; }
        public int? SigningBatchId { get; set; }
    }
}
