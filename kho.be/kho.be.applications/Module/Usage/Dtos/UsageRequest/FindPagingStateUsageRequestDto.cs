using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageRequest
{
    public class FindPagingStateUsageRequestDto : BaseRequestPagingDto
    {
        // true: chỉ phiếu còn dòng đang trình chờ ý kiến
        public bool? Pending { get; set; }
    }
}
