using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Category.Entities
{
    [Table(nameof(DocumentType), Schema = DbSchemas.DanhMuc)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(DocumentType)}")]
    [Index(nameof(Code), IsUnique = true, Name = UniqueCodeIndexName)]
    public class DocumentType : ISoftDelted
    {
        public const string UniqueCodeIndexName = $"IX_{nameof(DocumentType)}_{nameof(Code)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(DocumentTypeConst.CODE_MAX_LENGTH)]
        public string Code { get; set; } = String.Empty;
        [MaxLength(DocumentTypeConst.NAME_MAX_LENGTH)]
        public string Name { get; set; } = String.Empty;
        public int SortOrder { get; set; }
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
