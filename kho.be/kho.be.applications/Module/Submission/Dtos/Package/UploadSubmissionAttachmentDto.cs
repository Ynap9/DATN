using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Submission.Dtos.Package
{
    public class UploadSubmissionAttachmentDto
    {
        public int Kind { get; set; }
        public List<IFormFile> Files { get; set; } = new();
    }
}
