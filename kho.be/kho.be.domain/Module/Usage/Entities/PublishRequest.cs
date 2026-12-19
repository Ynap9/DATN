using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Usage.Entities
{
    [Table(nameof(PublishRequest), Schema = DbSchemas.SuDung)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(PublishRequest)}")]
    [Index(nameof(Code), IsUnique = true, Name = UniqueCodeIndexName)]
    [Index(nameof(Status), IsUnique = false, Name = $"IX_{nameof(PublishRequest)}_{nameof(Status)}")]
    public class PublishRequest : ISoftDelted
    {
        public const string UniqueCodeIndexName = $"IX_{nameof(PublishRequest)}_{nameof(Code)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(PublishConst.CODE_MAX_LENGTH)]
        public string Code { get; set; } = String.Empty;
        [MaxLength(PublishConst.REASON_MAX_LENGTH)]
        public string Reason { get; set; } = String.Empty;
        public int Status { get; set; }
        [MaxLength(450)]
        public string ProposedBy { get; set; } = String.Empty;
        public DateTime ProposedDate { get; set; }
        [MaxLength(450)]
        public string? DecidedBy { get; set; }
        public DateTime? DecidedDate { get; set; }
        [MaxLength(PublishConst.DECISION_NOTE_MAX_LENGTH)]
        public string? DecisionNote { get; set; }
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
