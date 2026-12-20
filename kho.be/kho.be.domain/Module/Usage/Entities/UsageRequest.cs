using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Usage.Entities
{
    // Phiếu yêu cầu đọc / sao của độc giả (TT06 PL VII); từng hồ sơ / văn bản xin ở UsageRequestItem
    [Table(nameof(UsageRequest), Schema = DbSchemas.SuDung)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(UsageRequest)}")]
    [Index(nameof(Code), IsUnique = true, Name = UniqueCodeIndexName)]
    [Index(nameof(ReaderUserId), IsUnique = false, Name = $"IX_{nameof(UsageRequest)}_{nameof(ReaderUserId)}")]
    [Index(nameof(Status), IsUnique = false, Name = $"IX_{nameof(UsageRequest)}_{nameof(Status)}")]
    public class UsageRequest : ISoftDelted
    {
        public const string UniqueCodeIndexName = $"IX_{nameof(UsageRequest)}_{nameof(Code)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(UsageRequestConst.CODE_MAX_LENGTH)]
        public string Code { get; set; } = String.Empty;
        [MaxLength(450)]
        public string ReaderUserId { get; set; } = String.Empty;
        public int Kind { get; set; }
        [MaxLength(UsageRequestConst.PURPOSE_MAX_LENGTH)]
        public string Purpose { get; set; } = String.Empty;
        [MaxLength(UsageRequestConst.RESEARCH_TOPIC_MAX_LENGTH)]
        public string? ResearchTopic { get; set; }
        [MaxLength(UsageRequestConst.OBJECT_KEY_MAX_LENGTH)]
        public string? EvidenceObjectKey { get; set; }
        [MaxLength(UsageRequestConst.FILE_NAME_MAX_LENGTH)]
        public string? EvidenceFileName { get; set; }
        public int DeliveryMethod { get; set; }
        [MaxLength(UsageRequestConst.DELIVERY_ADDRESS_MAX_LENGTH)]
        public string? DeliveryAddress { get; set; }
        public int Status { get; set; }
        public DateTime ReceivedDate { get; set; }
        public DateTime Deadline { get; set; }
        public DateTime? ReadUntil { get; set; }
        [MaxLength(450)]
        public string? PaidConfirmedBy { get; set; }
        public DateTime? PaidConfirmedDate { get; set; }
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
