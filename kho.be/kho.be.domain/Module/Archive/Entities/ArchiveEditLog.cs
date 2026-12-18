using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    // Mỗi lần lưu đặc tả (sửa, khôi phục, chuyển nhóm) một dòng; giá trị cũ → mới giữ dạng thô để khôi phục đặt lại đúng
    [Table(nameof(ArchiveEditLog), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(TargetType), nameof(TargetId), IsUnique = false, Name = $"IX_{nameof(ArchiveEditLog)}_{nameof(TargetType)}_{nameof(TargetId)}")]
    public class ArchiveEditLog : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int TargetType { get; set; }
        public int TargetId { get; set; }
        public int DossierId { get; set; }
        public int Kind { get; set; }
        public string ChangesJson { get; set; } = String.Empty;
        [MaxLength(ArchiveConst.DECISION_NOTE_MAX_LENGTH)]
        public string? Reason { get; set; }
        public int? RestoreOfId { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public DateTime? DeletedDate { get; set; }
        public bool Deleted { get; set; }
        public string? DeletedBy { get; set; }
    }
}
