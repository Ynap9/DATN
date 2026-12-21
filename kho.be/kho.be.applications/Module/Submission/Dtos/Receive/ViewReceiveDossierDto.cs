using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Receive
{
    // Một hồ sơ Chờ duyệt của đăng ký với cờ trùng, cảnh báo của gói và kết quả đánh giá
    public class ViewReceiveDossierDto
    {
        public int Id { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public int DocumentCount { get; set; }
        public bool IsDuplicate { get; set; }
        public int? DuplicateDecision { get; set; }
        public string? DuplicateDecisionName { get; set; }
        public List<string> Warnings { get; set; } = new();
        public int PassedDocumentCount { get; set; }
        public int FailedDocumentCount { get; set; }
        public int UnreviewedDocumentCount { get; set; }
        public bool DossierFailed { get; set; }
        public string? DossierReason { get; set; }
        // REVIEW_RESULT_*; null khi chưa đánh giá xong
        public int? Result { get; set; }
        public string? ResultName { get; set; }
    }
}
