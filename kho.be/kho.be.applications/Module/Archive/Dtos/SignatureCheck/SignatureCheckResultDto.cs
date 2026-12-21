using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.SignatureCheck
{
    public class SignatureCheckResultDto
    {
        public int DocumentCount { get; set; }
        public List<SignatureCheckCountDto> Counts { get; set; } = [];
    }

}
