using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Approval
{
    public class FindPagingApprovalDto : BaseRequestPagingDto
    {
        // Đã trình hoặc Hoàn thành; trống là cả hai
        public int? Status { get; set; }
        public int? Year { get; set; }
    }
}
