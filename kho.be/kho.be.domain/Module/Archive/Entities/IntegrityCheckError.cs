using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    // Lỗi tìm thấy trong đợt kiểm là hồ sơ quá trình kiểm nên không xoá; Id long vì một đợt có thể ghi nhiều dòng
    [Table(nameof(IntegrityCheckError), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(RunId), nameof(Kind), IsUnique = false, Name = $"IX_{nameof(IntegrityCheckError)}_{nameof(RunId)}_{nameof(Kind)}")]
    public class IntegrityCheckError
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }
        public int RunId { get; set; }
        public int DossierId { get; set; }
        public int? DocumentId { get; set; }
        public int Kind { get; set; }
        [MaxLength(ArchiveConst.FILE_NAME_MAX_LENGTH)]
        public string? FileName { get; set; }
        // Địa chỉ lưu trữ của tệp lỗi
        [MaxLength(ArchiveConst.OBJECT_KEY_MAX_LENGTH)]
        public string? ObjectKey { get; set; }
        [MaxLength(IntegrityCheckConst.MESSAGE_MAX_LENGTH)]
        public string Message { get; set; } = String.Empty;
        public int FixStatus { get; set; }
        [MaxLength(IntegrityCheckConst.FIX_NOTE_MAX_LENGTH)]
        public string? FixNote { get; set; }
        [MaxLength(450)]
        public string? FixedBy { get; set; }
        public DateTime? FixedDate { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
