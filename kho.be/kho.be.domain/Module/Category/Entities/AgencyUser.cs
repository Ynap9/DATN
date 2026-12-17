using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Category.Entities
{
    [Table(nameof(AgencyUser), Schema = DbSchemas.DanhMuc)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(AgencyUser)}")]
    [Index(nameof(AgencyId), IsUnique = false, Name = $"IX_{nameof(AgencyUser)}_{nameof(AgencyId)}")]
    [Index(nameof(UserId), IsUnique = true, Name = UniqueUserIndexName)]
    public class AgencyUser : ISoftDelted
    {
        public const string UniqueUserIndexName = $"IX_{nameof(AgencyUser)}_{nameof(UserId)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int AgencyId { get; set; }
        [MaxLength(450)]
        public string UserId { get; set; } = String.Empty;
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? DeletedDate { get; set; }
        public bool Deleted { get; set; }
        [MaxLength(450)]
        public string? DeletedBy { get; set; }
    }
}
