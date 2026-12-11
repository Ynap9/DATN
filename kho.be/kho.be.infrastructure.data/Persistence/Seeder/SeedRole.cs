using kho.be.domain.Module.Auth.Entities;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Core;
using kho.be.shared.Utils;

namespace kho.be.infrastructure.data.Persistence.Seeder
{
    // Vai trò hệ thống của base; vai trò nghiệp vụ (Viên chức nghiệp vụ, Lãnh đạo phê duyệt...) seed khi làm module
    public static class SeedRole
    {
        private static readonly (string Name, string Description)[] DefaultRoles =
        [
            (RoleConstants.ROLE_SUPER_ADMIN, "Quản trị hệ thống"),
            (RoleConstants.ROLE_KHO_ADMIN, "Quản trị kho"),
        ];

        // Thêm vai trò còn thiếu, không sửa vai trò đã có
        public static void Seed(KhoDbContext dbContext)
        {
            var existingNames = dbContext.Roles.Select(r => r.Name).ToHashSet();
            var newRoles = DefaultRoles
                .Where(r => !existingNames.Contains(r.Name))
                .Select(r => new Role
                {
                    Name = r.Name,
                    Description = r.Description,
                    IsSystem = 1,
                    CreatedBy = AuditLogConstants.SYSTEM_USER,
                }).ToList();
            if (newRoles.Count == 0)
            {
                return;
            }
            dbContext.Roles.AddRange(newRoles);
            dbContext.AuditLogs.Add(new AuditLog
            {
                Action = AuditLogConstants.ACTION_SEED_ROLE,
                ActionType = AuditLogConstants.ACTION_TYPE_CREATE,
                Content = $"Khởi tạo vai trò mặc định: {String.Join(", ", newRoles.Select(r => r.Name))}",
                NewData = AuditLogUtils.ToJson(newRoles.Select(r => new { r.Name, r.Description })),
                Source = nameof(SeedRole),
                CreatedDate = DateTimeUtils.GetVietnamTime(),
            });
            dbContext.SaveChanges();
        }
    }
}
