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
}
