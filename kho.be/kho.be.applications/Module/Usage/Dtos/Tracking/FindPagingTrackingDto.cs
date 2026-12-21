using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Dtos.Tracking
{
    public class FindPagingTrackingDto : BaseRequestPagingDto
    {
        public int? Type { get; set; }
        // Trạng thái theo bảng gốc của loại việc, dùng kèm Type
        public int? Status { get; set; }
        public int? DueState { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}
