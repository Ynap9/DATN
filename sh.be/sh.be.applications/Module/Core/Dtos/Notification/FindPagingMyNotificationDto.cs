using Microsoft.AspNetCore.Mvc;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Core.Dtos.Notification
{
    public class FindPagingMyNotificationDto : BaseRequestPagingDto
    {
        [FromQuery(Name = "isRead")]
        public bool? IsRead { get; set; }
        [FromQuery(Name = "type")]
        public string? Type { get; set; }
        // Lọc theo nhóm Type (vd. mọi IMPORT_*); dùng cùng type thì phải thoả cả hai
        [FromQuery(Name = "types")]
        public List<string>? Types { get; set; }
        [FromQuery(Name = "projectId")]
        public int? ProjectId { get; set; }
        [FromQuery(Name = "fromDate")]
        public DateTime? FromDate { get; set; }
        [FromQuery(Name = "toDate")]
        public DateTime? ToDate { get; set; }
    }
}
