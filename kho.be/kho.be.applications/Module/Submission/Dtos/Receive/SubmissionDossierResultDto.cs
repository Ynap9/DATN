using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Receive
{
    // Kết quả xử lý nghiệp vụ của một hồ sơ, dùng cho phê duyệt và văn bản phê duyệt
    public class SubmissionDossierResultDto
    {
        public int Id { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public int DocumentCount { get; set; }
        public int? DuplicateDecision { get; set; }
        public string? DecisionNote { get; set; }
        public int? Result { get; set; }
        public string? FailedReason { get; set; }
    }
}
