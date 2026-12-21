using kho.be.applications.Module.Submission.Dtos.Registration;

namespace kho.be.applications.Module.Submission.Dtos.Dossier
{
    public class SubmissionProcessZipParametersDto
    {
        public int RegistrationId { get; set; }
        public string ObjectKey { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
    }
}
