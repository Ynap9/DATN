using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Packaging.Entities
{
    [Table(nameof(PackageSchemaField), Schema = DbSchemas.DongGoi)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(PackageSchemaField)}")]
    [Index(nameof(PackageSchemaId), nameof(ElementName), IsUnique = true, Name = UniqueElementIndexName)]
    [Index(nameof(PackageSchemaId), nameof(SortOrder), Name = $"IX_{nameof(PackageSchemaField)}_{nameof(PackageSchemaId)}_{nameof(SortOrder)}")]
    public class PackageSchemaField : ISoftDelted
    {
        public const string UniqueElementIndexName = $"IX_{nameof(PackageSchemaField)}_{nameof(PackageSchemaId)}_{nameof(ElementName)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int PackageSchemaId { get; set; }
        [MaxLength(50)]
        public string ElementName { get; set; } = String.Empty;
        [MaxLength(200)]
        public string DisplayName { get; set; } = String.Empty;
        public int DataType { get; set; }
        public int? MaxLength { get; set; }
        public int Requirement { get; set; }
        [MaxLength(50)]
        public string? ConditionElement { get; set; }
        [MaxLength(100)]
        public string? ConditionValues { get; set; }
        [MaxLength(50)]
        public string? CodeGroup { get; set; }
        public bool AllowMultipleValues { get; set; }
        [MaxLength(2000)]
        public string? Description { get; set; }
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
