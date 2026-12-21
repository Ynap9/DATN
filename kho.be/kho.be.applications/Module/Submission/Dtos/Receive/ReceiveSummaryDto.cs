using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Receive
{
    // 10 thông tin tiếp nhận (TT05 Đ23.1) + số đếm xử lý nghiệp vụ
    public class ReceiveSummaryDto
    {
        public int Id { get; set; }
        public string? Code { get; set; }
        public string AgencyCode { get; set; } = String.Empty;
        public string AgencyName { get; set; } = String.Empty;
        public int PackageCount { get; set; }
        public int CatalogCount { get; set; }
        public int ApprovedBeforeCount { get; set; }
        public int ReceivedIntoSystemCount { get; set; }
        public long TotalSize { get; set; }
        public string TotalSizeText { get; set; } = String.Empty;
        public int? SubmissionNo { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public DateTime? ApprovalDeadline { get; set; }
        public bool IsOverdue { get; set; }
        public DateTime? SubmittedForApprovalDate { get; set; }
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
        public int UnreviewedCount { get; set; }
        public int UndecidedDuplicateCount { get; set; }
        public int DecidedDuplicateCount { get; set; }
    }
}
