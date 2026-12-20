using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Auth.Dtos.Permission;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Utils;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Auth.Implements
{
    public class PermissionService : BaseService, IPermissionService
    {
        public PermissionService(KhoDbContext khoDbContext, IMapper mapper, ILogger<PermissionService> logger, IRequestContext requestContext, TimeProvider timeProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
        }

        // Danh sách phẳng mọi quyền, FE tự dựng cây
        public List<GetListPermissionDto> GetListPermission()
        {
            _logger.LogInformation($"{nameof(GetListPermission)}");
            return _khoDbContext.Permissions
                .Select(p => new GetListPermissionDto
                {
                    ParentKey = p.ParentKey ?? "",
                    Key = p.Key,
                }).ToList();
        }

        // SuperAdmin có mọi quyền; người khác có quyền khi một vai trò được cấp key đó, kể cả suy theo cây
        public bool HasAnyPermission(string userId, string[] permissionKeys)
        {
            if (PermissionTreeUtils.IsSuperAdmin(GetRoleNames(userId)))
            {
                return true;
            }
            // Nối qua Role để vai trò đã xoá mềm không còn cấp quyền
            var grantedKeys = (from ur in _khoDbContext.UserRoles
                               join r in _khoDbContext.Roles on ur.RoleId equals r.Id
                               join rp in _khoDbContext.RolePermissions on r.Id equals rp.RoleId
                               where ur.UserId == userId
                               select rp.PermissionKey).Distinct().ToList();
            var permissions = _khoDbContext.Permissions
                .Select(p => new { p.Key, p.ParentKey })
                .AsEnumerable()
                .Select(p => (p.Key, p.ParentKey))
                .ToList();
            return PermissionTreeUtils.HasAnyPermission(permissions, grantedKeys, permissionKeys);
        }

        // Tên các vai trò còn hiệu lực của người dùng
        public List<string> GetRoleNames(string userId)
        {
            return (from ur in _khoDbContext.UserRoles
                    join r in _khoDbContext.Roles on ur.RoleId equals r.Id
                    where ur.UserId == userId
                    select r.Name).ToList();
        }

        // Quản trị: SuperAdmin hoặc Quản trị kho
        public bool IsAdmin(string userId)
        {
            return PermissionTreeUtils.IsAdmin(GetRoleNames(userId));
        }

        // Quản trị hệ thống: có mọi quyền và thấy mọi dữ liệu
        public bool IsSuperAdmin(string userId)
        {
            return PermissionTreeUtils.IsSuperAdmin(GetRoleNames(userId));
        }
    }
}
