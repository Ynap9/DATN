using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageRequest
{
    public class CreateUsageRequestResultDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public DateTime Deadline { get; set; }
    }
}
