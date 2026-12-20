namespace kho.be.applications.Module.Submission.Dtos.Receive
{
    // Kết quả đánh giá của một hồ sơ trong lần nạp, dùng dựng báo cáo xử lý
    public class SubmissionReceiveDossierResultDto
    {
        public int Id { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public int? AccessionPackageId { get; set; }
        public bool IsDuplicate { get; set; }
        public int? DuplicateDecision { get; set; }
        public string? DecisionNote { get; set; }
        public int DocumentCount { get; set; }
        public int PassedDocumentCount { get; set; }
        public int FailedDocumentCount { get; set; }
        public int UnreviewedDocumentCount { get; set; }
        public string? DossierReason { get; set; }
        public string? FailedReason { get; set; }
        public int? Result { get; set; }
    }
}
