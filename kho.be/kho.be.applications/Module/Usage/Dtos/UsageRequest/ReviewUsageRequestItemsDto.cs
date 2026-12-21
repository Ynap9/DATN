using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageRequest
{
    // Viên chức xét nhiều dòng một lần; dòng có điều kiện "Đồng ý" nghĩa là đồng ý trình QLNN
    public class ReviewUsageRequestItemsDto
    {
        public List<ReviewUsageRequestItemDto> Items { get; set; } = [];
    }

    public class ReviewUsageRequestItemDto
    {
        public int ItemId { get; set; }
        public bool Agree { get; set; }
        public string? Opinion { get; set; }
        public string? RejectReason { get; set; }
    }
}
