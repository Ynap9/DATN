using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    [Table(nameof(FondsGroup), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(FondsGroup)}")]
    [Index(nameof(FondsId), IsUnique = false, Name = $"IX_{nameof(FondsGroup)}_{nameof(FondsId)}")]
    public class FondsGroup : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int FondsId { get; set; }
        public int? ParentId { get; set; }
        public int Level { get; set; }
        [MaxLength(FondsConst.GROUP_NAME_MAX_LENGTH)]
        public string Name { get; set; } = String.Empty;
        public int SortOrder { get; set; }
        public bool IsSystem { get; set; }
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
