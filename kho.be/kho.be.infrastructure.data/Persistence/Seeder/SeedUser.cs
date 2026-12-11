using kho.be.domain.Module.Auth.Entities;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Core;
using kho.be.shared.Settings;
using kho.be.shared.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace kho.be.infrastructure.data.Persistence.Seeder
{
    // Tài khoản quản trị khởi tạo đọc từ cấu hình Seed:Admin (user-secrets), không để mật khẩu trong code
    public static class SeedUser
    {
        // Tạo tài khoản quản trị nếu chưa có và gắn vai trò SuperAdmin; tài khoản đã có thì giữ nguyên, không đổi mật khẩu.
        // UserManager chỉ có API async
        public static async Task SeedAsync(KhoDbContext dbContext, UserManager<AppUser> userManager, SeedAdminSettings settings)
        {
            if (string.IsNullOrWhiteSpace(settings.UserName) || string.IsNullOrWhiteSpace(settings.Email) || string.IsNullOrWhiteSpace(settings.Password))
            {
                throw new InvalidOperationException(SeedConst.ADMIN_CONFIG_MISSING_MESSAGE);
            }
            var superAdminRole = dbContext.Roles.FirstOrDefault(r => r.Name == RoleConstants.ROLE_SUPER_ADMIN)
                ?? throw new InvalidOperationException(String.Format(SeedConst.ROLE_MISSING_MESSAGE, RoleConstants.ROLE_SUPER_ADMIN));

            var normalizedUserName = userManager.NormalizeName(settings.UserName);
            var admin = dbContext.Users.FirstOrDefault(u => u.NormalizedUserName == normalizedUserName);
            if (admin == null)
            {
                admin = new AppUser
                {
                    UserName = settings.UserName,
                    Email = settings.Email,
                    FullName = SeedConst.ADMIN_FULL_NAME,
                    EmailConfirmed = true,
                    CreatedBy = AuditLogConstants.SYSTEM_USER,
                };
                var result = await userManager.CreateAsync(admin, settings.Password);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(String.Format(SeedConst.ADMIN_CREATE_FAILED_MESSAGE, String.Join("; ", result.Errors.Select(e => e.Description))));
                }
            }
            // Dòng đã xoá mềm vẫn giữ khoá ghép: khôi phục thay vì thêm mới
            var userRole = dbContext.UserRoles.IgnoreQueryFilters().FirstOrDefault(ur => ur.UserId == admin.Id && ur.RoleId == superAdminRole.Id);
            if (userRole is { Deleted: false })
            {
                return;
            }
            if (userRole != null)
            {
                userRole.Deleted = false;
                userRole.DeletedBy = null;
                userRole.DeletedDate = null;
            }
            else
            {
                dbContext.UserRoles.Add(new UserRole
                {
                    UserId = admin.Id,
                    RoleId = superAdminRole.Id,
                    CreatedBy = AuditLogConstants.SYSTEM_USER,
                });
            }
            dbContext.AuditLogs.Add(new AuditLog
            {
                UserId = admin.Id,
                Action = AuditLogConstants.ACTION_SEED_USER,
                ActionType = AuditLogConstants.ACTION_TYPE_CREATE,
                Content = $"Khởi tạo tài khoản quản trị {admin.UserName}",
                Source = nameof(SeedUser),
                CreatedDate = DateTimeUtils.GetVietnamTime(),
            });
            dbContext.SaveChanges();
        }
    }
}
