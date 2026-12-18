using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveImport
{
    public class CreateArchiveImportDto
    {
        public int FondsId { get; set; }
        public int AgencyId { get; set; }
        public List<IFormFile> Files { get; set; } = new();
        // Gửi lại cùng RequestId trả lần nộp cũ, không tạo lần nộp mới
        public Guid RequestId { get; set; }
    }

    public class CreateArchiveImportResultDto
    {
        public int AccessionId { get; set; }
        public int? BackgroundTaskId { get; set; }
    }

    public class FindArchiveImportByIdDto
    {
        public int Id { get; set; }
        public int FondsId { get; set; }
        public string FondsCode { get; set; } = String.Empty;
        public string FondsName { get; set; } = String.Empty;
        public int AgencyId { get; set; }
        public string AgencyName { get; set; } = String.Empty;
        public int? AccessionNo { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int? BackgroundTaskId { get; set; }
        public int PackageCount { get; set; }
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        public int PendingDuplicateCount { get; set; }
        public int SkippedCount { get; set; }
        public int FailedPackageCount { get; set; }
        public long TotalSize { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime? CreatedDate { get; set; }
        public List<ArchiveImportPackageResultDto> Packages { get; set; } = new();
    }

    public class GetListAccessionByFondsDto
    {
        public int Id { get; set; }
        public int? AccessionNo { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int AgencyId { get; set; }
        public string AgencyName { get; set; } = String.Empty;
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public string? CreatedByName { get; set; }
    }
}
