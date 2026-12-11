using kho.be.shared.Interfaces;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace kho.be.domain.Module.Auth.Entities
{
    // Bảng Identity để schema dbo như mặc định; không đặt query filter xoá mềm để các chỗ tra tên vẫn ra tên người đã xoá
    public class AppUser : IdentityUser, ISoftDelted
    {
        [MaxLength(250)]
        public string FullName { get; set; } = String.Empty;
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public bool Deleted { get; set; }
        public DateTime? DeletedDate { get; set; }
        [MaxLength(450)]
        public string? DeletedBy { get; set; }
    }
}
