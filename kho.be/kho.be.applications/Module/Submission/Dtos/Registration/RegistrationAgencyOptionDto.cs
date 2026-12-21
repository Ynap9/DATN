using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    // Bộ lọc cơ quan cho viên chức
    public class RegistrationAgencyOptionDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = String.Empty;
    }
}
