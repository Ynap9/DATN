using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    public class RegistrationFondsDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public int? ClassificationType { get; set; }
    }
}
