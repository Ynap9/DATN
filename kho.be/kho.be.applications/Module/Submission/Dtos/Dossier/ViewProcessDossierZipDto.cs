using kho.be.applications.Module.Submission.Dtos.Registration;

namespace kho.be.applications.Module.Submission.Dtos.Dossier
{
    // Trạng thái ZIP hồ sơ quá trình (tác vụ nén gần nhất); Sẵn sàng tải thì kèm link tạm
    public class ViewProcessDossierZipDto
    {
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int? BackgroundTaskId { get; set; }
        public int? Progress { get; set; }
        public DateTime? FinishedDate { get; set; }
        public string? FileName { get; set; }
        public string? DownloadUrl { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
