using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Packaging;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveImport
{
    // Một gói đã đọc đạt, chờ ghi thành hồ sơ: trạng thái, mã hồ sơ và khoá PDF do nơi gọi quyết
    public record ArchivePackageWriteItem(
        ArchivePackageReadResult Read,
        AccessionPackage Package,
        int Status,
        int? DuplicateOfId,
        Func<string, string> DocumentObjectKey);
}
