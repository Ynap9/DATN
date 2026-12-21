using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageRequest
{
    public class FindPagingUsageRequestDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
        public int? Kind { get; set; }
        public bool? IsOverdue { get; set; }
        // Tab Chờ duyệt của Lãnh đạo: phiếu có đợt đã trình, chưa duyệt
        public bool? WaitingApproval { get; set; }
    }
}
