using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Submission.Dtos.Package
{
    // Khoảng số thứ tự mục lục cơ quan khai cho một ZIP (tuỳ chọn, cùng thứ tự với Files)
    public class PackageRangeDto
    {
        public int? FromNo { get; set; }
        public int? ToNo { get; set; }
    }

    public class UploadSubmissionPackageDto
    {
        // Gửi lại cùng RequestId (mạng chập chờn) trả lượt tải cũ, không tạo gói mới
        public Guid RequestId { get; set; }
        public List<IFormFile> Files { get; set; } = new();
        public List<PackageRangeDto> Ranges { get; set; } = new();
    }

    public class UploadSubmissionPackageResultDto
    {
        public int AccessionId { get; set; }
        public int? BackgroundTaskId { get; set; }
        public List<int> PackageIds { get; set; } = new();
    }

    // Tham số tác vụ nền kiểm gói: các gói của một lượt tải
    public class SubmissionPackageCheckParametersDto
    {
        public int RegistrationId { get; set; }
        public List<int> PackageIds { get; set; } = new();
    }

    public class SubmissionPackageCheckResultDto
    {
        public int RegistrationId { get; set; }
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
        public int MissingCount { get; set; }
        public int RegistrationStatus { get; set; }
    }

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

    // Gói đã nộp của một đăng ký + đối chiếu mục lục (C7)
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

    public class UploadSubmissionAttachmentDto
    {
        public int Kind { get; set; }
        public List<IFormFile> Files { get; set; } = new();
    }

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
