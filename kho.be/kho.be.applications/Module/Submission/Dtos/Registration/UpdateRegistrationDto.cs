using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    public class UpdateRegistrationDto : SaveRegistrationDto
    {
        public int Id { get; set; }
    }
}
