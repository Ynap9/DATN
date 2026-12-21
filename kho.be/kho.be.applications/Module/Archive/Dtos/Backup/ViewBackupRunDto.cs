using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    public class ViewBackupRunDto
    {
        public int Id { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public int Trigger { get; set; }
        public string TriggerName { get; set; } = String.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int? BackgroundTaskId { get; set; }
        public DateTime StartedDate { get; set; }
        public DateTime? FinishedDate { get; set; }
        public int ObjectCount { get; set; }
        public long TotalBytes { get; set; }
        public long? DatabaseBytes { get; set; }
        public bool HasDatabaseFile { get; set; }
        public string? DatabaseFileName { get; set; }
        // Bản CSDL đủ và đạt RESTORE VERIFYONLY; trống khi lượt chưa kiểm tới
        public bool? DatabaseVerified { get; set; }
        public string? Bucket { get; set; }
        public string? BackupPrefix { get; set; }
        public int? BaseRunId { get; set; }
        public int? StorageMediumId { get; set; }
        public string? StorageMediumCode { get; set; }
        public string? CheckNote { get; set; }
        public string? ErrorText { get; set; }
        public string? ProposedFix { get; set; }
        public string? Location { get; set; }
        public string? Result { get; set; }
        public DateTime? PurgedDate { get; set; }
        public string? CreatedBy { get; set; }
        public string CreatedByName { get; set; } = String.Empty;
    }
}
