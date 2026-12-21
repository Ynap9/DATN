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
}
