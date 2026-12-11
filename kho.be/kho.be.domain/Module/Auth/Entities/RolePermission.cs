using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Auth.Entities
{
    // Khoá ghép (RoleId, PermissionKey) khai trong KhoDbContext
    [Table(nameof(RolePermission), Schema = DbSchemas.Auth)]
    public class RolePermission : ISoftDelted
    {
        public int RoleId { get; set; }
        [MaxLength(250)]
        public string PermissionParentKey { get; set; } = String.Empty;
        [MaxLength(250)]
        public string PermissionKey { get; set; } = String.Empty;
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public bool Deleted { get; set; }
        public DateTime? DeletedDate { get; set; }
        [MaxLength(450)]
        public string? DeletedBy { get; set; }
    }
}
