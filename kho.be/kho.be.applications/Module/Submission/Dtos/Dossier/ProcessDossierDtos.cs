using kho.be.applications.Module.Submission.Dtos.Registration;

namespace kho.be.applications.Module.Submission.Dtos.Dossier
{
    // Hồ sơ quá trình thu nộp của một đăng ký Hoàn thành
    public class ViewProcessDossierDto
    {
        public int RegistrationId { get; set; }
        public string? Code { get; set; }
        public string AgencyName { get; set; } = String.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public string? DecisionNo { get; set; }
        public DateTime? DecisionDate { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public string? ReceivedByName { get; set; }
        public DateTime? SubmittedForApprovalDate { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public string? ApprovedByName { get; set; }
        public DateTime? ReportedDate { get; set; }
        public List<ViewStatusHistoryDto> Histories { get; set; } = new();
        public List<ProcessDossierStepDto> Steps { get; set; } = new();
        public List<ProcessDossierFileDto> Files { get; set; } = new();
    }

    // Một bước của quá trình thu nộp: chuyển trạng thái hoặc ký văn bản
    public class ProcessDossierStepDto
    {
        public DateTime Date { get; set; }
        public string Name { get; set; } = String.Empty;
        public string? UserName { get; set; }
    }

    // Một tệp của hồ sơ quá trình; HasFile false thì chỉ liệt kê (văn bản chưa sinh)
    public class ProcessDossierFileDto
    {
        public int Group { get; set; }
        public string GroupName { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public string? FileName { get; set; }
        public DateTime? Date { get; set; }
        public string? Note { get; set; }
        public bool HasFile { get; set; }
        public int? MinutesId { get; set; }
        public int? AttachmentId { get; set; }
    }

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

    public class SubmissionProcessZipParametersDto
    {
        public int RegistrationId { get; set; }
        public string ObjectKey { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
    }

    // Kết quả gửi báo cáo: số người nhận chuông, số mail gửi được
    public class ViewSubmissionReportDto
    {
        public DateTime ReportedDate { get; set; }
        public int RecipientCount { get; set; }
        public int MailSentCount { get; set; }
    }
}
