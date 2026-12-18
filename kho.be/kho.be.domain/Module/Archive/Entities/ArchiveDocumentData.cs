using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    // Không xoá mềm: sửa / xoá là xoá cứng dòng con của văn bản
    [Table(nameof(ArchiveDocumentData), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(DocumentId), IsUnique = false, Name = $"IX_{nameof(ArchiveDocumentData)}_{nameof(DocumentId)}")]
    [Index(nameof(FieldId), nameof(ShortValue), IsUnique = false, Name = $"IX_{nameof(ArchiveDocumentData)}_{nameof(FieldId)}_{nameof(ShortValue)}")]
    public class ArchiveDocumentData
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int DocumentId { get; set; }
        public int FieldId { get; set; }
        // Giá trị như trong EAD: ngày dd/MM/yyyy, mã "01"
        [MaxLength(ArchiveConst.VALUE_MAX_LENGTH)]
        public string Value { get; set; } = String.Empty;
        [MaxLength(ArchiveConst.SHORT_VALUE_MAX_LENGTH)]
        public string ShortValue { get; set; } = String.Empty;
        // Hai cột để lọc khoảng theo trường Ngày / Số
        [Column(TypeName = "date")]
        public DateTime? DateValue { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal? NumberValue { get; set; }
    }
}
