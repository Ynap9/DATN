using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    public class SubmitRegistrationResultDto
    {
        public string Code { get; set; } = String.Empty;
        public string? Warning { get; set; }
    }
}
