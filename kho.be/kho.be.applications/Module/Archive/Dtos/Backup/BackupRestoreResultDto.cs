using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    public class BackupRestoreResultDto
    {
        public int IncidentId { get; set; }
        public int RestoredFileCount { get; set; }
        public int FailedFileCount { get; set; }
    }
}
