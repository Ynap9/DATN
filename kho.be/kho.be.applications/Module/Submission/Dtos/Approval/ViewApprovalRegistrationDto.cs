using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Approval
{
    // Một dòng danh sách Phê duyệt
    public class ViewApprovalRegistrationDto
    {
        public int Id { get; set; }
        public string? Code { get; set; }
        public string AgencyName { get; set; } = String.Empty;
        public int? SubmissionNo { get; set; }
        public int DossierCount { get; set; }
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public DateTime? ReceivedDate { get; set; }
        public DateTime? SubmittedForApprovalDate { get; set; }
        public DateTime? ApprovalDeadline { get; set; }
        // Đã trình mà quá hạn phê duyệt 60 ngày (TT05 Đ25.6)
        public bool IsOverdue { get; set; }
        public string? DecisionNo { get; set; }
        public DateTime? DecisionDate { get; set; }
        public DateTime? ApprovedDate { get; set; }
    }
}
