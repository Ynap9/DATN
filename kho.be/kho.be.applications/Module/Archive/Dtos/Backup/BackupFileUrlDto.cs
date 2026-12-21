using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    public class BackupFileUrlDto
    {
        public string FileName { get; set; } = String.Empty;
        public string Url { get; set; } = String.Empty;
    }
}
