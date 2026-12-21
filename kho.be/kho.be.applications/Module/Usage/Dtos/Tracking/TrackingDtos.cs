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

    // Một việc đang chờ xử lý; RefId là id ở bảng gốc để mở màn chi tiết
    public class GetListTrackingDto
    {
        public int Type { get; set; }
        public string TypeName { get; set; } = String.Empty;
        public int RefId { get; set; }
        public string? Code { get; set; }
        public string? SenderName { get; set; }
        public string? Organization { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int Step { get; set; }
        public string StepName { get; set; } = String.Empty;
        public DateTime? SubmittedDate { get; set; }
        public DateTime Deadline { get; set; }
        public int DueState { get; set; }
        // Số ngày làm việc: dương là còn, âm là quá, 0 là hết hạn hôm nay
        public int RemainingDays { get; set; }
    }

    public class TrackingRemindResultDto
    {
        public int ItemCount { get; set; }
        public int NotifiedUserCount { get; set; }
    }
}
