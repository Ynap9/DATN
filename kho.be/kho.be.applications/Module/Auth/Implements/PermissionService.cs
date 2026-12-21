using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Auth.Dtos.Permission;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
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

        // Hồ sơ chưa Đang lưu chỉ người có quyền xem nội bộ hoặc viên chức tiếp nhận thu nộp mới xem
        public bool CanViewInternalArchive(string userId)
        {
            return HasAnyPermission(userId, [PermissionConstants.FUNCTION_ARCHIVE_INTERNAL_VIEW, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE]);
        }

        public void EnsureDossierVisible(string userId, int dossierId)
        {
            var status = _khoDbContext.ArchiveDossiers.Where(d => d.Id == dossierId).Select(d => (int?)d.Status).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            if (status != ArchiveConst.STATUS_ACTIVE && !CanViewInternalArchive(userId))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            }
        }

        public void EnsureDocumentVisible(string userId, int documentId)
        {
            var dossierId = _khoDbContext.ArchiveDocuments.Where(d => d.Id == documentId).Select(d => (int?)d.DossierId).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
            EnsureDossierVisible(userId, dossierId);
        }

        // Hồ sơ Đã hủy chỉ còn đặc tả và lịch sử, tệp và gói AIP đã xoá: mọi đường mở tệp phải báo hồ sơ đã huỷ
        public void EnsureDossierNotDestroyed(int dossierId)
        {
            if (_khoDbContext.ArchiveDossiers.Any(d => d.Id == dossierId && d.Status == ArchiveConst.STATUS_DESTROYED))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorDossierDestroyed);
            }
        }

        // Người dùng chưa xoá có quyền permissionKey, kể cả được cấp qua key cha
        public List<string> FindUserIdsWithPermission(string permissionKey)
        {
            var permissions = _khoDbContext.Permissions.Select(p => new { p.Key, p.ParentKey }).AsEnumerable().Select(p => (p.Key, p.ParentKey)).ToList();
            var roleIds = (from r in _khoDbContext.Roles
                           join rp in _khoDbContext.RolePermissions on r.Id equals rp.RoleId
                           select new { RoleId = r.Id, rp.PermissionKey }).ToList()
                .GroupBy(g => g.RoleId)
                .Where(g => PermissionTreeUtils.ResolveGrantedKeys(permissions, g.Select(x => x.PermissionKey)).Contains(permissionKey))
                .Select(g => g.Key)
                .ToList();
            return (from ur in _khoDbContext.UserRoles
                    join u in _khoDbContext.Users on ur.UserId equals u.Id
                    where roleIds.Contains(ur.RoleId) && !u.Deleted
                    select ur.UserId).Distinct().ToList();
        }
    }
}
