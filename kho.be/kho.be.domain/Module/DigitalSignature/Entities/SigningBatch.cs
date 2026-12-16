using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.DigitalSignature.Entities
{
    [Table(nameof(SigningBatch), Schema = DbSchemas.KySo)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(SigningBatch)}")]
    public class SigningBatch : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int TemplateId { get; set; }
        [MaxLength(100)]
        public string? CertificateThumbprint { get; set; }
        [MaxLength(64)]
        public string? CertificateSerialNumber { get; set; }
        [MaxLength(500)]
        public string? CertificateSubject { get; set; }
        [MaxLength(500)]
        public string? CertificateIssuer { get; set; }
        public int Status { get; set; }
        public int TotalFiles { get; set; }
        public int SignedFiles { get; set; }
        public int FailedFiles { get; set; }
        [MaxLength(1000)]
        public string? StopReason { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        [MaxLength(500)]
        public string? SignedFolderName { get; set; }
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
