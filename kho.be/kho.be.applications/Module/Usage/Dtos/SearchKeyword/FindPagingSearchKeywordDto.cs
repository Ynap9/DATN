using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Usage.Dtos.SearchKeyword
{
    // Bộ lọc từ khoá đã tìm, dùng chung cho danh sách và xuất Excel (xuất bỏ qua trang)
    public class FindPagingSearchKeywordDto : BaseRequestPagingDto
    {
        // Lấy theo ngày: từ đầu ngày FromDate tới hết ngày ToDate
        [FromQuery(Name = "fromDate")]
        public DateTime? FromDate { get; set; }
        [FromQuery(Name = "toDate")]
        public DateTime? ToDate { get; set; }
        [FromQuery(Name = "userId")]
        public string? UserId { get; set; }
        // SearchKeywordConst.AUDIENCE_*
        [FromQuery(Name = "audience")]
        public int? Audience { get; set; }
    }
}
