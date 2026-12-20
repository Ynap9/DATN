using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    // Sự cố và phục hồi (TT05 Đ31, PL VII mẫu 04): phục hồi tệp chạy trong hệ thống, phục hồi CSDL làm ngoài hệ thống và ghi lại kết quả
    [Table(nameof(BackupIncident), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Status), IsUnique = false, Name = $"IX_{nameof(BackupIncident)}_{nameof(Status)}")]
    public class BackupIncident : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public DateTime OccurredDate { get; set; }
        // BackupConst.CAUSE_*
        public int CauseType { get; set; }
        [MaxLength(BackupConst.TEXT_MAX_LENGTH)]
        public string Description { get; set; } = String.Empty;
        // Biện pháp cách ly
        [MaxLength(BackupConst.TEXT_MAX_LENGTH)]
        public string? Isolation { get; set; }
        // Phạm vi ảnh hưởng
        [MaxLength(BackupConst.TEXT_MAX_LENGTH)]
        public string? Scope { get; set; }
        // Địa chỉ thiết bị lưu trữ, in vào biên bản
        [MaxLength(BackupConst.SHORT_TEXT_MAX_LENGTH)]
        public string? Device { get; set; }
        // Lượt sao lưu Đạt dùng để phục hồi (gợi ý: lượt Đạt gần nhất trước thời điểm sự cố)
        public int? RestoreRunId { get; set; }
        public int? BackgroundTaskId { get; set; }
        [MaxLength(450)]
        public string? RestoredBy { get; set; }
        public DateTime? RestoredDate { get; set; }
        public int RestoredFileCount { get; set; }
        public int FailedFileCount { get; set; }
        // Kết quả từng tệp phục hồi (JSON): tệp, hồ sơ, SHA-256 đúng / lệch / thiếu
        public string? RestoreDetailJson { get; set; }
        // Kết quả kiểm lại dữ liệu sau phục hồi (TT05 Đ31.5)
        [MaxLength(BackupConst.TEXT_MAX_LENGTH)]
        public string? CheckResult { get; set; }
        [MaxLength(BackupConst.TEXT_MAX_LENGTH)]
        public string? Result { get; set; }
        // Phục hồi CSDL làm bằng SQL Server ngoài hệ thống: ai, khi nào, kết quả
        [MaxLength(450)]
        public string? DatabaseRestoredBy { get; set; }
        public DateTime? DatabaseRestoredDate { get; set; }
        [MaxLength(BackupConst.TEXT_MAX_LENGTH)]
        public string? DatabaseRestoreResult { get; set; }
        // BackupConst.INCIDENT_STATUS_*
        public int Status { get; set; }
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        [MaxLength(450)]
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public DateTime? DeletedDate { get; set; }
        public bool Deleted { get; set; }
        [MaxLength(450)]
        public string? DeletedBy { get; set; }
    }
}
