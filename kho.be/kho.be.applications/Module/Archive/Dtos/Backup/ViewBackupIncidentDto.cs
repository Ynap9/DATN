using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    public class ViewBackupIncidentDto
    {
        public int Id { get; set; }
        public DateTime OccurredDate { get; set; }
        public int CauseType { get; set; }
        public string CauseTypeName { get; set; } = String.Empty;
        public string Description { get; set; } = String.Empty;
        public string? Isolation { get; set; }
        public string? Scope { get; set; }
        public string? Device { get; set; }
        public int? RestoreRunId { get; set; }
        public string? RestoreRunName { get; set; }
        public int? BackgroundTaskId { get; set; }
        public string? RestoredByName { get; set; }
        public DateTime? RestoredDate { get; set; }
        public int RestoredFileCount { get; set; }
        public int FailedFileCount { get; set; }
        public string? CheckResult { get; set; }
        public string? Result { get; set; }
        public string? DatabaseRestoredByName { get; set; }
        public DateTime? DatabaseRestoredDate { get; set; }
        public string? DatabaseRestoreResult { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public string CreatedByName { get; set; } = String.Empty;
        public DateTime? CreatedDate { get; set; }
        // Chỉ ở trang chi tiết
        public List<BackupRestoreFileDto>? RestoreFiles { get; set; }
        public List<BackupRestoreDossierDto>? RestoreDossiers { get; set; }
    }

    public class BackupRestoreFileDto
    {
        public string ObjectKey { get; set; } = String.Empty;
        public int? DossierId { get; set; }
        public int? SourceRunId { get; set; }
        public int Result { get; set; }
        public string ResultName { get; set; } = String.Empty;
        public string? Sha256 { get; set; }
    }

    // Tiến độ phục hồi gộp theo hồ sơ; DossierId trống là các tệp không thuộc hồ sơ nào
    public class BackupRestoreDossierDto
    {
        public int? DossierId { get; set; }
        public string? FileCode { get; set; }
        public int FileCount { get; set; }
        public int RestoredCount { get; set; }
        public int FailedCount { get; set; }
    }
}
