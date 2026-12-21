using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    // Manifest JSON của một lượt trên bộ thứ hai: phục hồi đọc lại để biết tệp nào nằm ở lượt nào
    public class BackupManifestDto
    {
        public int RunId { get; set; }
        public int Kind { get; set; }
        public int? BaseRunId { get; set; }
        public DateTime StartedDate { get; set; }
        public string? DatabaseFileKey { get; set; }
        public long? DatabaseBytes { get; set; }
        public List<BackupManifestObjectDto> Objects { get; set; } = [];
    }

    public class BackupManifestObjectDto
    {
        public string Key { get; set; } = String.Empty;
        public long Size { get; set; }
        public string Sha256 { get; set; } = String.Empty;
    }
}
