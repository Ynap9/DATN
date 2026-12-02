using Microsoft.AspNetCore.Mvc;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Core.Dtos.BackgroundTask
{
    public class FindPagingBackgroundTaskDto : BaseRequestPagingDto
    {
        [FromQuery(Name = "kind")]
        public string? Kind { get; set; }
        [FromQuery(Name = "status")]
        public int? Status { get; set; }
        [FromQuery(Name = "projectId")]
        public int? ProjectId { get; set; }
        [FromQuery(Name = "documentTypeId")]
        public int? DocumentTypeId { get; set; }
        [FromQuery(Name = "fromDate")]
        public DateTime? FromDate { get; set; }
        [FromQuery(Name = "toDate")]
        public DateTime? ToDate { get; set; }
    }
}
