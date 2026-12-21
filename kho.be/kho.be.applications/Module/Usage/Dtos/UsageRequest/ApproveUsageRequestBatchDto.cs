using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageRequest
{
    // Lãnh đạo duyệt đợt; dòng nào đổi Đồng ý → Từ chối thì liệt kê kèm lý do
    public class ApproveUsageRequestBatchDto
    {
        public List<RejectUsageRequestItemDto> RejectItems { get; set; } = [];
    }

    public class RejectUsageRequestItemDto
    {
        public int ItemId { get; set; }
        public string? Reason { get; set; }
    }
}
