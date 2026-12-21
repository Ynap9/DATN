using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Approval
{
    // Kết quả tác vụ nền nén hồ sơ không đạt
    public class SubmissionReturnZipResultDto
    {
        public string ObjectKey { get; set; } = String.Empty;
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        public long? TotalSize { get; set; }
    }
}
