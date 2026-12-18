using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    [Table(nameof(ArchiveDocument), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(ArchiveDocument)}")]
    [Index(nameof(DossierId), nameof(OrderNo), IsUnique = false, Name = $"IX_{nameof(ArchiveDocument)}_{nameof(DossierId)}_{nameof(OrderNo)}")]
    [Index(nameof(DocId), IsUnique = false, Name = $"IX_{nameof(ArchiveDocument)}_{nameof(DocId)}")]
    [Index(nameof(FondsId), nameof(Sha256), IsUnique = false, Name = $"IX_{nameof(ArchiveDocument)}_{nameof(FondsId)}_{nameof(Sha256)}")]
    public class ArchiveDocument : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int DossierId { get; set; }
        public int FondsId { get; set; }
        public int DocumentTypeId { get; set; }
        [MaxLength(ArchiveConst.DOC_ID_MAX_LENGTH)]
        public string DocId { get; set; } = String.Empty;
        // Số sau dấu chấm cuối của docId
        public int OrderNo { get; set; }
        [MaxLength(ArchiveConst.FILE_NAME_MAX_LENGTH)]
        public string FileName { get; set; } = String.Empty;
        [MaxLength(ArchiveConst.OBJECT_KEY_MAX_LENGTH)]
        public string ObjectKey { get; set; } = String.Empty;
        public long FileSize { get; set; }
        [MaxLength(ArchiveConst.SHA256_LENGTH)]
        public string Sha256 { get; set; } = String.Empty;
        // Cảnh báo lúc nạp (docCode sai dạng) để viên chức sửa sau
        [MaxLength(ArchiveConst.WARNING_MAX_LENGTH)]
        public string? Warning { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public DateTime? DeletedDate { get; set; }
        public bool Deleted { get; set; }
        public string? DeletedBy { get; set; }
    }
}
