using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Submission.Dtos.Receive
{
    public class FindPagingReceiveDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
    }
}
