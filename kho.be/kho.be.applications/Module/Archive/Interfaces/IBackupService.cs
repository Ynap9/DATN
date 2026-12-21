using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Archive.Dtos.Backup;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IBackupService
    {
        int Start(StartBackupDto dto);
        Task RunScheduled(int kind);
        Task<BackupRunResultDto> RunFromJob(int runId, IBackgroundTaskProgress? progress);
        void FailInterrupted(int runId, string? message);
        int RecoverInterrupted();
        Task<BackupPurgeResultDto> Purge();
        bool IsWriteLocked();
        Task<int> RemoveObjectsExceptLatestAsync(IReadOnlyCollection<string> keys, string prefix);
        PagingResult<ViewBackupRunDto> FindRunPaging(FindPagingBackupRunDto dto);
        ViewBackupRunDto FindRun(int runId);
        Task<PagingResult<BackupRunFileErrorDto>> FindRunFileErrors(int runId, BaseRequestPagingDto dto);
        BackupFileUrlDto FindDatabaseFileUrl(int runId);
        void UpdateRunReport(int runId, UpdateBackupRunReportDto dto);
        ExportFileDto ExportLog(DateTime fromDate, DateTime toDate);
        ExportFileDto ExportRunReport(int runId);
        ExportFileDto ExportQuarterReport(int year, int quarter);
        ExportFileDto CreateProcessZip(DateTime fromDate, DateTime toDate);
    }
}
