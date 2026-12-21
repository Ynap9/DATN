using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Submission.Dtos.Package
{
    public class ViewSubmissionAttachmentDto
    {
        public int Id { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
        public long Size { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime? CreatedDate { get; set; }
    }

    public class FindSubmissionAttachmentsDto
    {
        public bool CanEdit { get; set; }
        public List<ViewSubmissionAttachmentDto> Items { get; set; } = new();
    }
}
