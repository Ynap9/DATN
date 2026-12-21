using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    public class FindPagingBackupRunDto : BaseRequestPagingDto
    {
        public int? Kind { get; set; }
        public int? Status { get; set; }
        // Đã dọn tệp theo chu kỳ giữ hay chưa; trống là tất cả
        public bool? Purged { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}
