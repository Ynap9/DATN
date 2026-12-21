using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    // Kết quả soi một file lúc tải lên: FileRole null là không nhận; IsSkipped là bỏ qua (không báo lỗi), còn lại là từ chối
    public record PackageUploadCheck(string RelativePath, string FileName, string Extension, string? FileRole, string? Reason, bool IsSkipped)
    {
        public bool IsAccepted => FileRole != null;
    }
}
