using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Usage.Dtos.AccessLog
{
    // Bộ lọc nhật ký truy cập, dùng chung cho danh sách và xuất Excel (xuất bỏ qua trang)
    public class FindPagingAccessLogDto : BaseRequestPagingDto
    {
        // Lấy theo ngày: từ đầu ngày FromDate tới hết ngày ToDate
        [FromQuery(Name = "fromDate")]
        public DateTime? FromDate { get; set; }
        [FromQuery(Name = "toDate")]
        public DateTime? ToDate { get; set; }
        [FromQuery(Name = "userId")]
        public string? UserId { get; set; }
        // AccessLogConst.ACTION_*
        [FromQuery(Name = "action")]
        public int? Action { get; set; }
        // Mã hồ sơ chứa chuỗi này
        [FromQuery(Name = "fileCode")]
        public string? FileCode { get; set; }
    }
}
