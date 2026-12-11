using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Auth.Entities
{
    // Khoá chính là Key (chuỗi) như web thi công: RolePermission và FE đều tham chiếu theo Key
    [Table(nameof(Permission), Schema = DbSchemas.Auth)]
    [Index(nameof(Key), IsUnique = true, Name = $"IX_{nameof(Permission)}")]
    public class Permission : ISoftDelted
    {
        [Key]
        [MaxLength(250)]
        public string Key { get; set; } = String.Empty;
        [MaxLength(500)]
        public string Description { get; set; } = String.Empty;
        [MaxLength(250)]
        public string? ParentKey { get; set; }
        [MaxLength(50)]
        public string Module { get; set; } = String.Empty;
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public bool Deleted { get; set; }
        public DateTime? DeletedDate { get; set; }
        [MaxLength(450)]
        public string? DeletedBy { get; set; }
    }
}
