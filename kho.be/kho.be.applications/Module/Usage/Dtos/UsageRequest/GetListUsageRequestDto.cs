using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageRequest
{
    public class GetListUsageRequestDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public string? ReaderName { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public DateTime ReceivedDate { get; set; }
        public DateTime Deadline { get; set; }
        public bool IsOverdue { get; set; }
        public int ItemCount { get; set; }
        public int AtStateCount { get; set; }
        public int? PendingBatchNo { get; set; }
    }
}
