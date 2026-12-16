using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Packaging.Entities
{
    [Table(nameof(PackageCodeValue), Schema = DbSchemas.DongGoi)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(PackageCodeValue)}")]
    [Index(nameof(CodeGroup), nameof(Code), IsUnique = true, Name = UniqueCodeIndexName)]
    public class PackageCodeValue : ISoftDelted
    {
        public const string UniqueCodeIndexName = $"IX_{nameof(PackageCodeValue)}_{nameof(CodeGroup)}_{nameof(Code)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(50)]
        public string CodeGroup { get; set; } = String.Empty;
        [MaxLength(10)]
        public string Code { get; set; } = String.Empty;
        [MaxLength(200)]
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
