using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    // Hồ sơ gốc của một tệp (FondsId + Sha256) có ở nhiều hồ sơ cùng phông (TT05 Phụ lục I, tài liệu liên kết).
    // Mỗi tệp tối đa một dòng còn hiệu lực; đổi hồ sơ gốc thì xoá mềm dòng cũ, thêm dòng mới để giữ lịch sử
    [Table(nameof(DocumentFileLink), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(DocumentFileLink)}")]
    [Index(nameof(OriginalDossierId), IsUnique = false, Name = $"IX_{nameof(DocumentFileLink)}_{nameof(OriginalDossierId)}")]
    public class DocumentFileLink : ISoftDelted
    {
        public const string UniqueFileIndexName = $"IX_{nameof(DocumentFileLink)}_{nameof(FondsId)}_{nameof(Sha256)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int FondsId { get; set; }
        [MaxLength(ArchiveConst.SHA256_LENGTH)]
        public string Sha256 { get; set; } = String.Empty;
        public int OriginalDossierId { get; set; }
        public int OriginalDocumentId { get; set; }
        // Lý do đặt; dòng bị gỡ vì hồ sơ gốc chuyển Xem xét hủy thì ghi lý do gỡ (lý do đặt vẫn còn trong sự kiện PREMIS)
        [MaxLength(FileLinkConst.REASON_MAX_LENGTH)]
        public string? Reason { get; set; }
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
