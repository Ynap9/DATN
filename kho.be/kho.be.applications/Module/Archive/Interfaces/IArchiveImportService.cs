using kho.be.applications.Module.Archive.Dtos.ArchiveImport;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using System.IO.Compression;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IArchiveImportService
    {
        Task<CreateArchiveImportResultDto> Create(CreateArchiveImportDto dto);
        FindArchiveImportByIdDto FindById(int accessionId);
        List<GetListAccessionByFondsDto> FindByFonds(int fondsId);
        Task Delete(int accessionId);
        Task<ArchiveImportResultDto> ImportFromJob(int accessionId, int backgroundTaskId, string? userId, IBackgroundTaskProgress progress);
        void FailInterrupted(int accessionId, string message);
        ArchivePackageReadContext BuildPackageReadContext(string fondsCode, bool includeTailieu, string? registrationCode = null);
        Dictionary<string, ZipArchiveEntry> IndexZipEntries(ZipArchive zip);
        List<string> FindPackageRoots(Dictionary<string, ZipArchiveEntry> entries);
        ArchivePackageReadResult ReadPackageAt(Dictionary<string, ZipArchiveEntry> entries, string rootMetsPath, ArchivePackageReadContext context);
        Task UploadPackagePdfsAsync(Dictionary<string, ZipArchiveEntry> entries, ArchivePackageReadResult read, Func<string, string> documentObjectKey, Func<Task> heartbeat);
        List<ArchiveDossier> WriteDossiersFromPackages(Accession accession, ArchivePackageReadContext context, List<ArchivePackageWriteItem> items, string? userId, DateTime now);
    }
}
