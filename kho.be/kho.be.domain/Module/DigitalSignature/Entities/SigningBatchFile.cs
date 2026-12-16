using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.DigitalSignature.Entities
{
    [Table(nameof(SigningBatchFile), Schema = DbSchemas.KySo)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(SigningBatchFile)}")]
    [Index(nameof(SigningBatchId), nameof(Status), nameof(Order),
        Name = $"IX_{nameof(SigningBatchFile)}_{nameof(SigningBatchId)}_{nameof(Status)}_{nameof(Order)}")]
    public class SigningBatchFile : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int SigningBatchId { get; set; }
        public int Order { get; set; }
        [MaxLength(500)]
        public string FileName { get; set; } = String.Empty;
        [MaxLength(1000)]
        public string SourceObjectKey { get; set; } = String.Empty;
        [MaxLength(1000)]
        public string? SignedObjectKey { get; set; }
        [Column(TypeName = "char(64)")]
        [MaxLength(64)]
        public string? SourceSha256 { get; set; }
        [Column(TypeName = "char(64)")]
        [MaxLength(64)]
        public string? SignedSha256 { get; set; }
        public DateTime? OcspProducedAt { get; set; }
        [MaxLength(10)]
        public string? PadesLevel { get; set; }
        public int Status { get; set; }
        [MaxLength(1000)]
        public string? ErrorMessage { get; set; }
        public DateTime? SignedAt { get; set; }
        public DateTime? TimestampedAt { get; set; }
        public bool? IsSignatureValid { get; set; }
        [MaxLength(500)]
        public string? SignatureValidationMessage { get; set; }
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
