using kho.be.domain.Module.Auth.Entities;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Core;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;

namespace kho.be.infrastructure.data.Persistence.Seeder
{
    // Cây quyền là nguồn chuẩn trong code: mỗi lần khởi động đồng bộ bảng Permission theo danh sách này
    public static class SeedPermission
    {
        private static readonly (string Key, string Description, string? ParentKey, string Module)[] DefaultPermissions =
        [
            (PermissionConstants.MENU_AUTH, "Menu quản trị hệ thống", null, PermissionConstants.MODULE_AUTH),

            (PermissionConstants.MENU_USER, "Menu quản lý người dùng", PermissionConstants.MENU_AUTH, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_USER_VIEW, "Xem danh sách và thông tin chi tiết người dùng", PermissionConstants.MENU_USER, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_USER_CREATE, "Tạo mới tài khoản người dùng", PermissionConstants.MENU_USER, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_USER_UPDATE, "Cập nhật thông tin và vai trò của người dùng", PermissionConstants.MENU_USER, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_USER_DELETE, "Xóa tài khoản người dùng", PermissionConstants.MENU_USER, PermissionConstants.MODULE_AUTH),

            (PermissionConstants.MENU_ROLE, "Menu quản lý vai trò", PermissionConstants.MENU_AUTH, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_ROLE_VIEW, "Xem danh sách và thông tin chi tiết vai trò", PermissionConstants.MENU_ROLE, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_ROLE_CREATE, "Tạo mới vai trò", PermissionConstants.MENU_ROLE, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_ROLE_UPDATE, "Cập nhật tên và mô tả vai trò", PermissionConstants.MENU_ROLE, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_ROLE_DELETE, "Xóa vai trò khỏi hệ thống", PermissionConstants.MENU_ROLE, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_ROLE_ASSIGN_PERMISSION, "Gán hoặc thu hồi quyền của vai trò", PermissionConstants.MENU_ROLE, PermissionConstants.MODULE_AUTH),

            (PermissionConstants.MENU_PERMISSION, "Menu quản lý quyền", PermissionConstants.MENU_AUTH, PermissionConstants.MODULE_AUTH),
            (PermissionConstants.FUNCTION_PERMISSION_VIEW, "Xem danh sách quyền trong hệ thống", PermissionConstants.MENU_PERMISSION, PermissionConstants.MODULE_AUTH),

            (PermissionConstants.MENU_CORE, "Menu hệ thống", null, PermissionConstants.MODULE_CORE),
            (PermissionConstants.MENU_AUDIT_LOG, "Menu nhật ký hệ thống", PermissionConstants.MENU_CORE, PermissionConstants.MODULE_CORE),
            (PermissionConstants.FUNCTION_AUDIT_LOG_VIEW, "Xem danh sách và thông tin chi tiết nhật ký hệ thống", PermissionConstants.MENU_AUDIT_LOG, PermissionConstants.MODULE_CORE),
            (PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW, "Xem danh sách và chi tiết tác vụ nền", PermissionConstants.MENU_CORE, PermissionConstants.MODULE_CORE),

            (PermissionConstants.MENU_THU_NOP, "Menu thu nộp hồ sơ", null, PermissionConstants.MODULE_THU_NOP),
            (PermissionConstants.MENU_BAO_QUAN, "Menu bảo quản", null, PermissionConstants.MODULE_BAO_QUAN),
            (PermissionConstants.MENU_SU_DUNG, "Menu sử dụng tài liệu", null, PermissionConstants.MODULE_SU_DUNG),
            (PermissionConstants.MENU_HUY, "Menu huỷ tài liệu hết giá trị", null, PermissionConstants.MODULE_HUY),
            (PermissionConstants.MENU_DANH_MUC, "Menu danh mục", null, PermissionConstants.MODULE_DANH_MUC),
        ];

        // Xoá cứng quyền không còn trong danh sách (kèm dòng cấp quyền đó), thêm quyền mới, cập nhật mô tả / cha / module quyền đã có
        public static void Seed(KhoDbContext dbContext)
        {
            var defaultKeys = DefaultPermissions.Select(p => p.Key).ToHashSet();
            var existingPermissions = dbContext.Permissions.IgnoreQueryFilters().ToDictionary(p => p.Key);
            var obsoleteKeys = existingPermissions.Keys.Where(key => !defaultKeys.Contains(key)).ToList();
            var addedKeys = new List<string>();
            var modifiedKeys = new List<string>();

            if (obsoleteKeys.Count > 0)
            {
                dbContext.RolePermissions.RemoveRange(dbContext.RolePermissions.IgnoreQueryFilters().Where(rp => obsoleteKeys.Contains(rp.PermissionKey)));
                dbContext.Permissions.RemoveRange(obsoleteKeys.Select(key => existingPermissions[key]));
            }
            foreach (var (key, description, parentKey, module) in DefaultPermissions)
            {
                if (!existingPermissions.TryGetValue(key, out var existing))
                {
                    dbContext.Permissions.Add(new Permission
                    {
                        Key = key,
                        Description = description,
                        ParentKey = parentKey,
                        Module = module,
                        CreatedBy = AuditLogConstants.SYSTEM_USER,
                    });
                    addedKeys.Add(key);
                    continue;
                }
                if (existing.Description != description || existing.ParentKey != parentKey || existing.Module != module || existing.Deleted)
                {
                    existing.Description = description;
                    existing.ParentKey = parentKey;
                    existing.Module = module;
                    existing.Deleted = false;
                    existing.DeletedBy = null;
                    existing.DeletedDate = null;
                    modifiedKeys.Add(key);
                }
            }
            if (obsoleteKeys.Count == 0 && addedKeys.Count == 0 && modifiedKeys.Count == 0)
            {
                return;
            }
            dbContext.AuditLogs.Add(new AuditLog
            {
                Action = AuditLogConstants.ACTION_SEED_PERMISSION,
                ActionType = AuditLogConstants.ACTION_TYPE_UPDATE,
                Content = "Đồng bộ danh sách quyền theo cấu hình hệ thống",
                OldData = AuditLogUtils.ToJson(new { Deleted = obsoleteKeys }),
                NewData = AuditLogUtils.ToJson(new { Added = addedKeys, Modified = modifiedKeys }),
                Source = nameof(SeedPermission),
                CreatedDate = DateTimeUtils.GetVietnamTime(),
            });
            dbContext.SaveChanges();
        }
    }
}
