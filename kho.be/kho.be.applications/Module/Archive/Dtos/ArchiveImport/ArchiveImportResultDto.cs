using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Packaging;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveImport
{
    // Kết quả từng ZIP lưu ở Accession.ResultJson
    public class ArchiveImportPackageResultDto
    {
        public int AccessionPackageId { get; set; }
        public string FileName { get; set; } = String.Empty;
        public int Status { get; set; }
        public string? FileCode { get; set; }
        public int? DossierId { get; set; }
        public int DocumentCount { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }

    public class ArchiveImportResultDto
    {
        public int AccessionId { get; set; }
        public int? AccessionNo { get; set; }
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        public int PendingDuplicateCount { get; set; }
        public int SkippedCount { get; set; }
        public int FailedPackageCount { get; set; }
        public List<ArchiveImportPackageResultDto> Packages { get; set; } = new();
    }
}
