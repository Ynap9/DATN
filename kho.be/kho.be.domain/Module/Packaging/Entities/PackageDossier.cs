using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Packaging.Entities
{
    [Table(nameof(PackageDossier), Schema = DbSchemas.DongGoi)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(PackageDossier)}")]
    [Index(nameof(SessionId), Name = $"IX_{nameof(PackageDossier)}_{nameof(SessionId)}")]
    public class PackageDossier : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int SessionId { get; set; }
        public int ExcelDocumentId { get; set; }
        [MaxLength(100)]
        public string? PackageCode { get; set; }
        public int RowIndex { get; set; }
        [MaxLength(1000)]
        public string FolderName { get; set; } = String.Empty;
        [MaxLength(PackageSessionConst.STATUS_MAX_LENGTH)]
        public string Status { get; set; } = String.Empty;
        [MaxLength(4000)]
        public string? ErrorSummary { get; set; }
        public int DocumentCount { get; set; }
        [MaxLength(150)]
        public string? PackageObjid { get; set; }
        [MaxLength(500)]
        public string? PackageObjectKey { get; set; }
        [MaxLength(500)]
        public string? PackageFileName { get; set; }
        public long? PackageSize { get; set; }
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
