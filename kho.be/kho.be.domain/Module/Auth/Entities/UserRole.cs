using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Auth.Entities
{
    // Khoá ghép (UserId, RoleId) khai trong KhoDbContext
    [Table(nameof(UserRole), Schema = DbSchemas.Auth)]
    [Index(nameof(RoleId), Name = $"IX_{nameof(UserRole)}_{nameof(RoleId)}")]
    public class UserRole : ISoftDelted
    {
        [MaxLength(450)]
        public string UserId { get; set; } = String.Empty;
        public int RoleId { get; set; }
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public bool Deleted { get; set; }
        public DateTime? DeletedDate { get; set; }
        [MaxLength(450)]
        public string? DeletedBy { get; set; }
    }
}
