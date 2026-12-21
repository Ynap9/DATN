using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageRequest
{
    public class FindPagingMyUsageRequestDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
    }
}
