using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Category.Dtos.Agency
{
    public class FindPagingAgencyDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
    }
}
