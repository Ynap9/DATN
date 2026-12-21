using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    // "Sao lưu ngay" của viên chức: chỉ loại Gia tăng / Đầy đủ hằng tháng
    public class StartBackupDto
    {
        public int Kind { get; set; }
        public Guid RequestId { get; set; }
    }

    public class FindPagingBackupRunDto : BaseRequestPagingDto
    {
        public int? Kind { get; set; }
        public int? Status { get; set; }
        // Đã dọn tệp theo chu kỳ giữ hay chưa; trống là tất cả
        public bool? Purged { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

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

    // Một tệp lỗi của lượt Không đạt: thiếu hoặc lệch dung lượng trên bộ thứ hai
    public class BackupRunFileErrorDto
    {
        public string ObjectKey { get; set; } = String.Empty;
        public long PrimarySize { get; set; }
        public long? SecondarySize { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
    }

    // Phần viên chức nhập của biên bản sao lưu (PL VII mẫu 03) và đề xuất khắc phục khi Không đạt (TT05 Đ30.3d)
    public class UpdateBackupRunReportDto
    {
        public string? Location { get; set; }
        public string? ProposedFix { get; set; }
        public string? Result { get; set; }
    }

    public class BackupRunParametersDto
    {
        public int RunId { get; set; }
    }

    public class BackupRunResultDto
    {
        public int RunId { get; set; }
        public int Status { get; set; }
        public int ObjectCount { get; set; }
        public long TotalBytes { get; set; }
    }

    public class BackupPurgeResultDto
    {
        public int PurgedCount { get; set; }
        public int RecoveredCount { get; set; }
    }

    public class BackupFileUrlDto
    {
        public string FileName { get; set; } = String.Empty;
        public string Url { get; set; } = String.Empty;
    }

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

    public class FindPagingBackupIncidentDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
        // true: chỉ sự cố chưa Đã phục hồi
        public bool? Unrestored { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    // Ghi / sửa sự cố (TT05 Đ31.1–31.3) và kết quả kiểm lại sau phục hồi (Đ31.5)
    public class SaveBackupIncidentDto
    {
        public DateTime OccurredDate { get; set; }
        public int CauseType { get; set; }
        public string? Description { get; set; }
        public string? Isolation { get; set; }
        public string? Scope { get; set; }
        public string? Device { get; set; }
        public string? CheckResult { get; set; }
        public string? Result { get; set; }
    }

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

    // Phục hồi tệp: chọn hồ sơ, trống là mọi tệp của lượt (kể cả các lượt nền của lượt Gia tăng)
    public class RestoreBackupFilesDto
    {
        public int RunId { get; set; }
        public List<int>? DossierIds { get; set; }
        public Guid RequestId { get; set; }
    }

    public class BackupRestoreParametersDto
    {
        public int IncidentId { get; set; }
        public int RunId { get; set; }
        public List<int>? DossierIds { get; set; }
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

    public class BackupRestoreResultDto
    {
        public int IncidentId { get; set; }
        public int RestoredFileCount { get; set; }
        public int FailedFileCount { get; set; }
    }

    // Phục hồi cơ sở dữ liệu làm bằng SQL Server ngoài hệ thống: ghi ngày, kết quả (người là tài khoản ghi)
    public class RecordDatabaseRestoreDto
    {
        public DateTime RestoredDate { get; set; }
        public string? Result { get; set; }
    }
}
