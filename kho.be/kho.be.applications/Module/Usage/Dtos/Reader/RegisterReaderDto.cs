using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.Reader
{
    public class RegisterReaderDto : SaveReaderInfoDto
    {
        public IFormFile? Attachment { get; set; }
    }
}
