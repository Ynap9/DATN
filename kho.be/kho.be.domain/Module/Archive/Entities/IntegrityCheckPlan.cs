using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    [Table(nameof(IntegrityCheckPlan), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(IntegrityCheckPlan)}")]
    [Index(nameof(Year), IsUnique = true, Name = UniqueYearIndexName)]
    public class IntegrityCheckPlan : ISoftDelted
    {
        // Một năm một kế hoạch kiểm tra
        public const string UniqueYearIndexName = $"IX_{nameof(IntegrityCheckPlan)}_{nameof(Year)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int Year { get; set; }
        // Id phông kiểm trong năm, cách nhau dấu phẩy
        [MaxLength(IntegrityCheckConst.FONDS_IDS_MAX_LENGTH)]
        public string FondsIds { get; set; } = String.Empty;
        [MaxLength(IntegrityCheckConst.NOTE_MAX_LENGTH)]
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
