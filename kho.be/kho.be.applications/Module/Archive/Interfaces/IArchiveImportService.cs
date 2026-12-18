using kho.be.applications.Module.Archive.Dtos.ArchiveImport;
using kho.be.applications.Module.Core.Interfaces;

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
    }
}
