using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    // Một lượt sao lưu sang bộ thứ hai (TT05 Đ30): tệp của kho file + bản CSDL, kết quả kiểm và phần nhập của biên bản (PL VII mẫu 03)
    [Table(nameof(BackupRun), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Status), IsUnique = false, Name = $"IX_{nameof(BackupRun)}_{nameof(Status)}")]
    [Index(nameof(Kind), nameof(Status), nameof(StartedDate), IsUnique = false, Name = $"IX_{nameof(BackupRun)}_{nameof(Kind)}_{nameof(Status)}_{nameof(StartedDate)}")]
    public class BackupRun : ISoftDelted
    {
        // Mỗi lúc chỉ một lượt Đang chạy: hai yêu cầu cùng lúc thì yêu cầu sau vướng unique index
        public const string UniqueRunningIndexName = $"IX_{nameof(BackupRun)}_Running";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        // BackupConst.KIND_*
        public int Kind { get; set; }
        // BackupConst.TRIGGER_*
        public int Trigger { get; set; }
        // BackupConst.STATUS_*; còn lượt Đang chạy thì bộ lọc khoá ghi chặn thêm / sửa / xoá
        public int Status { get; set; }
        public int? BackgroundTaskId { get; set; }
        public DateTime StartedDate { get; set; }
        public DateTime? FinishedDate { get; set; }
        // Nhịp sống của lượt Đang chạy; quá BackupConst.HEARTBEAT_TIMEOUT_MINUTES không cập nhật thì coi là gián đoạn (khoá ghi tự nhả)
        public DateTime? HeartbeatDate { get; set; }
        public int ObjectCount { get; set; }
        public long TotalBytes { get; set; }
        // Thư mục của lượt trên bộ thứ hai: backup/{yyyyMMdd-HHmmss}-{kind}/
        [MaxLength(BackupConst.KEY_MAX_LENGTH)]
        public string? BackupPrefix { get; set; }
        [MaxLength(BackupConst.KEY_MAX_LENGTH)]
        public string? DatabaseFileKey { get; set; }
        public long? DatabaseBytes { get; set; }
        [MaxLength(BackupConst.KEY_MAX_LENGTH)]
        public string? ManifestKey { get; set; }
        // Lượt Gia tăng: lượt Đạt gần nhất làm mốc (chỉ chép object sửa sau mốc)
        public int? BaseRunId { get; set; }
        // Dòng sổ phương tiện của bộ thứ hai, in vào ô "Mã phương tiện lưu trữ"
        public int? StorageMediumId { get; set; }
        [MaxLength(BackupConst.TEXT_MAX_LENGTH)]
        public string? CheckNote { get; set; }
        [MaxLength(BackupConst.TEXT_MAX_LENGTH)]
        public string? ErrorText { get; set; }
        // Đề xuất khắc phục khi Không đạt (TT05 Đ30.3d), cũng là "Giải pháp khắc phục" của biên bản
        [MaxLength(BackupConst.TEXT_MAX_LENGTH)]
        public string? ProposedFix { get; set; }
        [MaxLength(BackupConst.SHORT_TEXT_MAX_LENGTH)]
        public string? Location { get; set; }
        [MaxLength(BackupConst.TEXT_MAX_LENGTH)]
        public string? Result { get; set; }
        // Đã xoá tệp của lượt trên bộ thứ hai theo chu kỳ giữ; dòng giữ lại cho nhật ký
        public DateTime? PurgedDate { get; set; }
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
