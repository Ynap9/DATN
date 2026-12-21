using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    public class BackupPurgeResultDto
    {
        public int PurgedCount { get; set; }
        public int RecoveredCount { get; set; }
    }
}
