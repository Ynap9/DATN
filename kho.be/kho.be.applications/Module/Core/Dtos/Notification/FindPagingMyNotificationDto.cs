using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Core.Dtos.Notification
{
    public class FindPagingMyNotificationDto : BaseRequestPagingDto
    {
        [FromQuery(Name = "isRead")]
        public bool? IsRead { get; set; }
        [FromQuery(Name = "type")]
        public string? Type { get; set; }
        // Lọc theo nhóm Type; dùng cùng type thì phải thoả cả hai
        [FromQuery(Name = "types")]
        public List<string>? Types { get; set; }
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
