using kho.be.domain.Module.Archive.Entities;

namespace kho.be.applications.Module.Usage.Dtos.UsageCopy
{
    // Dữ liệu một văn bản dùng chung khi dựng tệp xác thực và gói DIP
    public record UsageDipSourceDto(domain.Module.Usage.Entities.UsageRequest Request, ArchiveDocument Document, string FondsCode, string ArcDocCode, Dictionary<string, string> Values);
}
