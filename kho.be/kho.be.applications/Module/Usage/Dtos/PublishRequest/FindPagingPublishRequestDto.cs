using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Dtos.PublishRequest
{
    public class FindPagingPublishRequestDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
    }
}
