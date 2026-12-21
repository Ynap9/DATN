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

        // Quyền mặc định của vai trò nghiệp vụ chỉ gồm key Function: cây quyền coi chọn cha là có mọi con, cấp một key Menu là cấp luôn
        // quyền sửa / nạp gói nằm dưới nó. Luật theo module và đuôi key để key thêm về sau tự có quyền mặc định
        private static readonly Dictionary<string, Func<Permission, bool>> BusinessRoleRules = new()
        {
            [RoleConstants.ROLE_ARCHIVIST] = p => IsFunction(p)
                && ((p.Module == PermissionConstants.MODULE_BAO_QUAN && p.Key != PermissionConstants.FUNCTION_ARCHIVE_IMPORT)
                    || (p.Module == PermissionConstants.MODULE_DANH_MUC && IsView(p))
                    || p.Key == PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW
                    || p.Key == PermissionConstants.FUNCTION_PUBLISH_VIEW || p.Key == PermissionConstants.FUNCTION_PUBLISH_PROPOSE
                    || p.Key == PermissionConstants.FUNCTION_ACCESS_LOG_VIEW
                    || p.Key == PermissionConstants.FUNCTION_REGISTRATION_VIEW
                    || p.Key == PermissionConstants.FUNCTION_REGISTRATION_REVIEW
                    || p.Key == PermissionConstants.FUNCTION_SUBMISSION_RECEIVE
                    || p.Key == PermissionConstants.FUNCTION_DISPOSAL_LIST_VIEW || p.Key == PermissionConstants.FUNCTION_DISPOSAL_LIST_UPDATE
                    || p.Key == PermissionConstants.FUNCTION_SUBMISSION_DUE_VIEW
                    || p.Key == PermissionConstants.FUNCTION_DISPOSAL_VIEW || p.Key == PermissionConstants.FUNCTION_DISPOSAL_PROPOSE
                    || p.Key == PermissionConstants.FUNCTION_DISPOSAL_EXECUTE
                    || p.Key == PermissionConstants.FUNCTION_DASHBOARD_VIEW
                    || p.Key == PermissionConstants.FUNCTION_SYSTEM_SIGN),
            [RoleConstants.ROLE_READER_SERVICE] = p => p.Key == PermissionConstants.FUNCTION_ARCHIVE_VIEW
                || p.Key == PermissionConstants.FUNCTION_TOPIC_VIEW || p.Key == PermissionConstants.FUNCTION_PUBLISH_VIEW
                || p.Key == PermissionConstants.FUNCTION_SEARCH
                || p.Key == PermissionConstants.FUNCTION_READER_VIEW || p.Key == PermissionConstants.FUNCTION_READER_APPROVE
                || p.Key == PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW || p.Key == PermissionConstants.FUNCTION_COPY_ISSUE
                || p.Key == PermissionConstants.FUNCTION_TRACKING_VIEW || p.Key == PermissionConstants.FUNCTION_LEDGER_VIEW
                || p.Key == PermissionConstants.FUNCTION_SYSTEM_SIGN,
            [RoleConstants.ROLE_READER] = p => p.Key == PermissionConstants.FUNCTION_SEARCH || p.Key == PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE,
            // Lãnh đạo lưu trữ duyệt công bố (Luật Lưu trữ 2024 Đ43), không đề xuất
            [RoleConstants.ROLE_ARCHIVE_LEADER] = p => IsFunction(p)
                && ((IsView(p) && (p.Module == PermissionConstants.MODULE_BAO_QUAN || p.Module == PermissionConstants.MODULE_DANH_MUC))
                    || p.Key == PermissionConstants.FUNCTION_PUBLISH_VIEW || p.Key == PermissionConstants.FUNCTION_PUBLISH_APPROVE
                    || p.Key == PermissionConstants.FUNCTION_ACCESS_LOG_VIEW
                    || p.Key == PermissionConstants.FUNCTION_REGISTRATION_VIEW
                    || p.Key == PermissionConstants.FUNCTION_DISPOSAL_LIST_VIEW
                    || p.Key == PermissionConstants.FUNCTION_SUBMISSION_APPROVE
                    || p.Key == PermissionConstants.FUNCTION_DISPOSAL_VIEW || p.Key == PermissionConstants.FUNCTION_DISPOSAL_DECIDE
                    || p.Key == PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE || p.Key == PermissionConstants.FUNCTION_INFO_APPROVE
                    || p.Key == PermissionConstants.FUNCTION_TRACKING_VIEW || p.Key == PermissionConstants.FUNCTION_LEDGER_VIEW
                    || p.Key == PermissionConstants.FUNCTION_DASHBOARD_VIEW
                    || p.Key == PermissionConstants.FUNCTION_SYSTEM_SIGN),
            [RoleConstants.ROLE_AGENCY] = p => p.Key == PermissionConstants.FUNCTION_REGISTRATION_SUBMIT,
            // Cơ quan quản lý nhà nước về lưu trữ xét tài liệu tiếp cận có điều kiện (TT05 Đ36.1d) và thẩm định huỷ (TT05 Đ50)
            [RoleConstants.ROLE_STATE_MANAGER] = p => p.Key == PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE
                || p.Key == PermissionConstants.FUNCTION_DISPOSAL_VIEW || p.Key == PermissionConstants.FUNCTION_DISPOSAL_APPRAISE
                || p.Key == PermissionConstants.FUNCTION_SUBMISSION_REPORT_VIEW,
        };

        // SuperAdmin và Quản trị kho nhận mọi quyền còn thiếu (kể cả quyền mới thêm); không gỡ quyền đã cấp.
        // Vai trò nghiệp vụ chỉ nhận quyền mặc định một lần: khi vai trò vừa tạo hoặc key vừa thêm, nên quyền quản trị đã gỡ không bị cấp lại
        public static void Seed(KhoDbContext dbContext, List<string> addedRoleNames, List<string> addedPermissionKeys)
        {
            var permissions = dbContext.Permissions.ToList();
            var seededRoleNames = FullPermissionRoles.Concat(BusinessRoleRules.Keys).ToList();
            var roles = dbContext.Roles.Where(r => seededRoleNames.Contains(r.Name)).ToList();
            var adminAddedCount = 0;
            var businessGranted = new Dictionary<string, List<string>>();
            foreach (var role in roles)
            {
                // Dòng đã xoá mềm vẫn giữ khoá ghép nên phải tính cả nó, không thì thêm lại sẽ trùng khoá
                var grantedRows = dbContext.RolePermissions.IgnoreQueryFilters().Where(rp => rp.RoleId == role.Id).ToList();
                var grantedKeys = grantedRows.Select(rp => rp.PermissionKey).ToHashSet();
                List<Permission> missingPermissions;
                if (FullPermissionRoles.Contains(role.Name))
                {
                    foreach (var row in grantedRows.Where(rp => rp.Deleted))
                    {
                        row.Deleted = false;
                        row.DeletedBy = null;
                        row.DeletedDate = null;
                        adminAddedCount++;
                    }
                    missingPermissions = permissions.Where(p => !grantedKeys.Contains(p.Key)).ToList();
                    adminAddedCount += missingPermissions.Count;
                }
                else
                {
                    var rule = BusinessRoleRules[role.Name];
                    var isNewRole = addedRoleNames.Contains(role.Name);
                    missingPermissions = permissions
                        .Where(p => rule(p) && (isNewRole || addedPermissionKeys.Contains(p.Key)) && !grantedKeys.Contains(p.Key))
                        .ToList();
                    if (missingPermissions.Count > 0)
                    {
                        businessGranted[role.Name] = missingPermissions.Select(p => p.Key).ToList();
                    }
                }
                dbContext.RolePermissions.AddRange(missingPermissions.Select(p => new RolePermission
                {
                    RoleId = role.Id,
                    PermissionKey = p.Key,
                    PermissionParentKey = p.ParentKey ?? String.Empty,
                    CreatedBy = AuditLogConstants.SYSTEM_USER,
                }));
            }
            if (adminAddedCount == 0 && businessGranted.Count == 0)
            {
                return;
            }
            if (adminAddedCount > 0)
            {
                dbContext.AuditLogs.Add(new AuditLog
                {
                    Action = AuditLogConstants.ACTION_SEED_ROLE_PERMISSION,
                    ActionType = AuditLogConstants.ACTION_TYPE_CREATE,
                    Content = $"Cấp {adminAddedCount} quyền còn thiếu cho vai trò {String.Join(", ", FullPermissionRoles)}",
                    Source = nameof(SeedRolePermission),
                    CreatedDate = DateTimeUtils.GetVietnamTime(),
                });
            }
            if (businessGranted.Count > 0)
            {
                dbContext.AuditLogs.Add(new AuditLog
                {
                    Action = AuditLogConstants.ACTION_SEED_ROLE_PERMISSION,
                    ActionType = AuditLogConstants.ACTION_TYPE_CREATE,
                    Content = $"Cấp quyền mặc định cho vai trò nghiệp vụ {String.Join(", ", businessGranted.Keys)}",
                    NewData = AuditLogUtils.ToJson(businessGranted),
                    Source = nameof(SeedRolePermission),
                    CreatedDate = DateTimeUtils.GetVietnamTime(),
                });
            }
            dbContext.SaveChanges();
        }

        private static bool IsFunction(Permission permission)
        {
            return permission.Key.StartsWith(PermissionConstants.FUNCTION_KEY_PREFIX, StringComparison.Ordinal);
        }

        private static bool IsView(Permission permission)
        {
            return permission.Key.EndsWith(PermissionConstants.VIEW_KEY_SUFFIX, StringComparison.Ordinal);
        }
    }
}
