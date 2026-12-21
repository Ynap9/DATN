using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Approval
{
    public class ApproveSubmissionDto
    {
        public string? DecisionNo { get; set; }
        public DateTime? DecisionDate { get; set; }
    }
}
