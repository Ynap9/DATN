using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Approval
{
    // Tham số tác vụ nền nén hồ sơ không đạt
    public class SubmissionReturnZipParametersDto
    {
        public int RegistrationId { get; set; }
        public string ObjectKey { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
    }
}
