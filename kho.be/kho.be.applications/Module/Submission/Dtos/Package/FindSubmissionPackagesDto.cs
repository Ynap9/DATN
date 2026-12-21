using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Submission.Dtos.Package
{
    public class ViewSubmissionPackageDto
    {
        public int Id { get; set; }
        public int SortOrder { get; set; }
        public string FileName { get; set; } = String.Empty;
        public long Size { get; set; }
        public int? FromNo { get; set; }
        public int? ToNo { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        public int? BackgroundTaskId { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime? CreatedDate { get; set; }
    }

    // Gói đã nộp của một đăng ký + đối chiếu mục lục
    public class FindSubmissionPackagesDto
    {
        public int RegistrationId { get; set; }
        public int RegistrationStatus { get; set; }
        public int CatalogCount { get; set; }
        public int SubmittedCount { get; set; }
        public List<string> MissingCodes { get; set; } = new();
        public bool CanUpload { get; set; }
        public List<ViewSubmissionPackageDto> Packages { get; set; } = new();
    }
}
