using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    public class RejectRegistrationDto
    {
        public int? Reason { get; set; }
        public string? Note { get; set; }
    }
}
