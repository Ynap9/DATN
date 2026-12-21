using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.Reader
{
    public class FindPagingReaderDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
    }
}
