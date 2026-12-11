using kho.be.domain.Module.Auth.Entities;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Core;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;

namespace kho.be.infrastructure.data.Persistence.Seeder
{
    public static class SeedRolePermission
    {
        private static readonly string[] FullPermissionRoles = [RoleConstants.ROLE_SUPER_ADMIN, RoleConstants.ROLE_KHO_ADMIN];

        // SuperAdmin và Quản trị kho nhận mọi quyền còn thiếu (kể cả quyền mới thêm); không gỡ quyền đã cấp
        public static void Seed(KhoDbContext dbContext)
        {
            var roles = dbContext.Roles.Where(r => FullPermissionRoles.Contains(r.Name)).ToList();
            var permissions = dbContext.Permissions.ToList();
            var addedCount = 0;
            foreach (var role in roles)
            {
                // Dòng đã xoá mềm vẫn giữ khoá ghép nên phải tính cả nó, không thì thêm lại sẽ trùng khoá
                var grantedRows = dbContext.RolePermissions.IgnoreQueryFilters().Where(rp => rp.RoleId == role.Id).ToList();
                foreach (var row in grantedRows.Where(rp => rp.Deleted))
                {
                    row.Deleted = false;
                    row.DeletedBy = null;
                    row.DeletedDate = null;
                    addedCount++;
                }
                var grantedKeys = grantedRows.Select(rp => rp.PermissionKey).ToHashSet();
                var missingPermissions = permissions.Where(p => !grantedKeys.Contains(p.Key)).ToList();
                dbContext.RolePermissions.AddRange(missingPermissions.Select(p => new RolePermission
                {
                    RoleId = role.Id,
                    PermissionKey = p.Key,
                    PermissionParentKey = p.ParentKey ?? String.Empty,
                    CreatedBy = AuditLogConstants.SYSTEM_USER,
                }));
                addedCount += missingPermissions.Count;
            }
            if (addedCount == 0)
            {
                return;
            }
            dbContext.AuditLogs.Add(new AuditLog
            {
                Action = AuditLogConstants.ACTION_SEED_ROLE_PERMISSION,
                ActionType = AuditLogConstants.ACTION_TYPE_CREATE,
                Content = $"Cấp {addedCount} quyền còn thiếu cho vai trò {String.Join(", ", roles.Select(r => r.Name))}",
                Source = nameof(SeedRolePermission),
                CreatedDate = DateTimeUtils.GetVietnamTime(),
            });
            dbContext.SaveChanges();
        }
    }
}
