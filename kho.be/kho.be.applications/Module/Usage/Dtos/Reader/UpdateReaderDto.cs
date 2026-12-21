using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.Reader
{
    public class UpdateReaderDto : SaveReaderInfoDto
    {
        public int OrganizationScope { get; set; }
    }
}
