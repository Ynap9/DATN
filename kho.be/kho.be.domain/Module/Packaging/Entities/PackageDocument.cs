using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Packaging.Entities
{
    [Table(nameof(PackageDocument), Schema = DbSchemas.DongGoi)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(PackageDocument)}")]
    [Index(nameof(SessionId), Name = $"IX_{nameof(PackageDocument)}_{nameof(SessionId)}")]
    public class PackageDocument : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int SessionId { get; set; }
        public int? DossierId { get; set; }
        [MaxLength(PackageSessionConst.STATUS_MAX_LENGTH)]
        public string FileRole { get; set; } = String.Empty;
        public int? MetadataType { get; set; }
        [MaxLength(1000)]
        public string RelativePath { get; set; } = String.Empty;
        [MaxLength(500)]
        public string FileName { get; set; } = String.Empty;
        [MaxLength(10)]
        public string Extension { get; set; } = String.Empty;
        [MaxLength(100)]
        public string MimeType { get; set; } = String.Empty;
        [MaxLength(500)]
        public string ObjectKey { get; set; } = String.Empty;
        public long SizeBytes { get; set; }
        [MaxLength(64)]
        public string Sha256 { get; set; } = String.Empty;
        [MaxLength(100)]
        public string? DocKey { get; set; }
        [MaxLength(PackageSessionConst.STATUS_MAX_LENGTH)]
        public string Status { get; set; } = String.Empty;
        [MaxLength(2000)]
        public string? Reason { get; set; }
        public bool IsSigned { get; set; }
        [MaxLength(10)]
        public string? PdfAPart { get; set; }
        public int? PageCount { get; set; }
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
