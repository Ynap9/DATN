using kho.be.applications.Module.Submission.Dtos.Registration;

namespace kho.be.applications.Module.Submission.Dtos.Dossier
{
    // Một bước của quá trình thu nộp: chuyển trạng thái hoặc ký văn bản
    public class ProcessDossierStepDto
    {
        public DateTime Date { get; set; }
        public string Name { get; set; } = String.Empty;
        public string? UserName { get; set; }
    }
}
