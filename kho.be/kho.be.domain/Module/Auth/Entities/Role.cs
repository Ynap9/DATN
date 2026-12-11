using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Auth.Entities
{
    [Table(nameof(Role), Schema = DbSchemas.Auth)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(Role)}")]
    public class Role : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(250)]
        public string Name { get; set; } = String.Empty;
        [MaxLength(500)]
        public string Description { get; set; } = String.Empty;
        // 1: vai trò hệ thống tạo sẵn
        public int IsSystem { get; set; }
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public bool Deleted { get; set; }
        public DateTime? DeletedDate { get; set; }
        [MaxLength(450)]
        public string? DeletedBy { get; set; }
    }
}
