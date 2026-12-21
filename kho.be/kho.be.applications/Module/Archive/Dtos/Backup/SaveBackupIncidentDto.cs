using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    // Ghi / sửa sự cố (TT05 Đ31.1–31.3) và kết quả kiểm lại sau phục hồi (Đ31.5)
    public class SaveBackupIncidentDto
    {
        public DateTime OccurredDate { get; set; }
        public int CauseType { get; set; }
        public string? Description { get; set; }
        public string? Isolation { get; set; }
        public string? Scope { get; set; }
        public string? Device { get; set; }
        public string? CheckResult { get; set; }
        public string? Result { get; set; }
    }
}
