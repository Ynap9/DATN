using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    [Table(nameof(Fonds), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(Fonds)}")]
    [Index(nameof(Code), IsUnique = true, Name = UniqueCodeIndexName)]
    public class Fonds : ISoftDelted
    {
        public const string UniqueCodeIndexName = $"IX_{nameof(Fonds)}_{nameof(Code)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(FondsConst.CODE_MAX_LENGTH)]
        public string Code { get; set; } = String.Empty;
        [MaxLength(FondsConst.NAME_MAX_LENGTH)]
        public string Name { get; set; } = String.Empty;
        public int Type { get; set; }
        public int? AgencyId { get; set; }
        public int ClassificationType { get; set; }
        public int Status { get; set; }
        [Column(TypeName = "date")]
        public DateTime? ClosedDate { get; set; }
        [MaxLength(FondsConst.CLOSE_BASIS_MAX_LENGTH)]
        public string? CloseBasis { get; set; }
        [MaxLength(FondsConst.CLOSE_REASON_MAX_LENGTH)]
        public string? CloseReason { get; set; }
        [MaxLength(450)]
        public string? ClosedBy { get; set; }
        [MaxLength(FondsConst.LANGUAGE_MAX_LENGTH)]
        public string? Language { get; set; }
        public bool RiskRecovery { get; set; }
        [MaxLength(FondsConst.NOTE_MAX_LENGTH)]
        public string? Note { get; set; }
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
