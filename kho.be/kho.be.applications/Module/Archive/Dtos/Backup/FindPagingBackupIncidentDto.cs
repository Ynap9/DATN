using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    public class FindPagingBackupIncidentDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
        // true: chỉ sự cố chưa Đã phục hồi
        public bool? Unrestored { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}
