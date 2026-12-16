using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Packaging.Entities
{
    [Table(nameof(PackageSchema), Schema = DbSchemas.DongGoi)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(PackageSchema)}")]
    [Index(nameof(PackageType), nameof(MetadataType), IsUnique = true, Name = UniqueTypeIndexName)]
    public class PackageSchema : ISoftDelted
    {
        public const string UniqueTypeIndexName = $"IX_{nameof(PackageSchema)}_{nameof(PackageType)}_{nameof(MetadataType)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int PackageType { get; set; }
        public int MetadataType { get; set; }
        [MaxLength(PackageSchemaConst.NAME_MAX_LENGTH)]
        public string Name { get; set; } = String.Empty;
        [MaxLength(50)]
        public string XsdFileName { get; set; } = String.Empty;
        [MaxLength(20)]
        public string MetadataFilePrefix { get; set; } = String.Empty;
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
