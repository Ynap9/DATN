using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Operation.Dtos.Assignment
{
    public class FindPagingQaReviewerDto : BaseRequestPagingDto
    {
        // true: chỉ người nhập chưa được phân QA
        public bool? IsUnassigned { get; set; }
    }
}
