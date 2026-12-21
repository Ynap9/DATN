using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    public class BackupRunResultDto
    {
        public int RunId { get; set; }
        public int Status { get; set; }
        public int ObjectCount { get; set; }
        public long TotalBytes { get; set; }
    }
}
