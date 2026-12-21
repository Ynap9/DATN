using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.SignatureCheck
{
    public class SignatureCheckCountDto
    {
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int Count { get; set; }
    }

}
