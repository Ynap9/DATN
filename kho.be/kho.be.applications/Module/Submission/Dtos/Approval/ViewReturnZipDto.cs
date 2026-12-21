using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Approval
{
    // Trạng thái ZIP hồ sơ không đạt; Sẵn sàng tải thì kèm link tạm
    public class ViewReturnZipDto
    {
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int PassedDossierCount { get; set; }
        public int FailedDossierCount { get; set; }
        public int? BackgroundTaskId { get; set; }
        public int? Progress { get; set; }
        public string? FileName { get; set; }
        public long? TotalSize { get; set; }
        public string? DownloadUrl { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
