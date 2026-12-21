using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Submission.Dtos.Package
{
    public class SubmissionPackageCheckResultDto
    {
        public int RegistrationId { get; set; }
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
        public int MissingCount { get; set; }
        public int RegistrationStatus { get; set; }
    }
}
