using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Archive.Dtos.Backup;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IBackupIncidentService
    {
        int Create(SaveBackupIncidentDto dto);
        void Update(int incidentId, SaveBackupIncidentDto dto);
        PagingResult<ViewBackupIncidentDto> FindPaging(FindPagingBackupIncidentDto dto);
        ViewBackupIncidentDto FindById(int incidentId);
        ViewBackupRunDto? SuggestRestoreRun(int incidentId);
        int RestoreFiles(int incidentId, RestoreBackupFilesDto dto);
        Task<BackupRestoreResultDto> RestoreFromJob(BackupRestoreParametersDto parameters, string? userId, IBackgroundTaskProgress progress);
        void FailInterrupted(int incidentId);
        void RecordDatabaseRestore(int incidentId, RecordDatabaseRestoreDto dto);
        ExportFileDto ExportReport(int incidentId);
    }
}
