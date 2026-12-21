using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Receive
{
    // Một dòng danh sách Tiếp nhận
    public class ViewReceiveRegistrationDto
    {
        public int Id { get; set; }
        public string? Code { get; set; }
        public string AgencyName { get; set; } = String.Empty;
        public int? SubmissionNo { get; set; }
        // Hồ sơ Chờ duyệt đã đưa vào hệ thống
        public int DossierCount { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public DateTime? ApprovalDeadline { get; set; }
        public bool IsOverdue { get; set; }
        // Lúc đăng ký sang Chờ tiếp nhận (nộp đủ gói theo mục lục)
        public DateTime? CompletedDate { get; set; }
    }
}
