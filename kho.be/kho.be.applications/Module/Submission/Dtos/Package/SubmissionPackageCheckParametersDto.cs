using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Submission.Dtos.Package
{
    // Tham số tác vụ nền kiểm gói: các gói của một lượt tải
    public class SubmissionPackageCheckParametersDto
    {
        public int RegistrationId { get; set; }
        public List<int> PackageIds { get; set; } = new();
    }
}
