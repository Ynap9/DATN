using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Submission.Dtos.Package
{
    public class UploadSubmissionPackageResultDto
    {
        public int AccessionId { get; set; }
        public int? BackgroundTaskId { get; set; }
        public List<int> PackageIds { get; set; } = new();
    }
}
