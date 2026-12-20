using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    // Tệp cũ của văn bản khi bị thay bằng bản đã ký / ký lại; ArchiveDocument.ObjectKey luôn là bản hiện hành. Chỉ ghi thêm
    [Table(nameof(ArchiveDocumentVersion), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(DocumentId), nameof(VersionNo), IsUnique = true, Name = $"IX_{nameof(ArchiveDocumentVersion)}_{nameof(DocumentId)}_{nameof(VersionNo)}")]
    public class ArchiveDocumentVersion
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int DocumentId { get; set; }
        // Số thứ tự của tệp cũ, bắt đầu từ 1
        public int VersionNo { get; set; }
        [MaxLength(ArchiveConst.OBJECT_KEY_MAX_LENGTH)]
        public string ObjectKey { get; set; } = String.Empty;
        public long FileSize { get; set; }
        [MaxLength(ArchiveConst.SHA256_LENGTH)]
        public string Sha256 { get; set; } = String.Empty;
        // Vì sao tệp bị thay: SystemSigningConst.VERSION_REASON_*
        public int Reason { get; set; }
        public int? SigningBatchFileId { get; set; }
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
