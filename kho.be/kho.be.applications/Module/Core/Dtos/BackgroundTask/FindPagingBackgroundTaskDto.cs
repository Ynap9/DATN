using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Core.Dtos.BackgroundTask
{
    public class FindPagingBackgroundTaskDto : BaseRequestPagingDto
    {
        [FromQuery(Name = "kind")]
        public string? Kind { get; set; }
        [FromQuery(Name = "status")]
        public int? Status { get; set; }
        [FromQuery(Name = "refType")]
        public string? RefType { get; set; }
        [FromQuery(Name = "refId")]
        public string? RefId { get; set; }
        [FromQuery(Name = "fromDate")]
        public DateTime? FromDate { get; set; }
        [FromQuery(Name = "toDate")]
        public DateTime? ToDate { get; set; }
    }
}
