using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.EntityFrameworkCore;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;

namespace kho.be.applications.Module.Archive.Implements
{
    public static class ArchiveQueryHelper
    {
        // Người được cấp một key (kể cả qua key cha), chưa xoá: người nhận thông báo theo quyền
        public static List<string> FindUserIdsWithPermission(KhoDbContext khoDbContext, string permissionKey)
        {
            var permissions = khoDbContext.Permissions.Select(p => new { p.Key, p.ParentKey }).AsEnumerable().Select(p => (p.Key, p.ParentKey)).ToList();
            var grants = (from r in khoDbContext.Roles
                          join rp in khoDbContext.RolePermissions on r.Id equals rp.RoleId
                          select new { RoleId = r.Id, rp.PermissionKey }).ToList();
            var roleIds = grants.GroupBy(g => g.RoleId)
                .Where(g => PermissionTreeUtils.ResolveGrantedKeys(permissions, g.Select(x => x.PermissionKey)).Contains(permissionKey))
                .Select(g => g.Key)
                .ToList();
            return (from ur in khoDbContext.UserRoles
                    join u in khoDbContext.Users on ur.UserId equals u.Id
                    where roleIds.Contains(ur.RoleId) && !u.Deleted
                    select ur.UserId).Distinct().ToList();
        }

        // Người phục vụ độc giả chỉ thấy hồ sơ Đang lưu; hồ sơ chờ xử lý trùng / xem xét hủy / không tiếp nhận và gói AIP cần quyền riêng.
        // Viên chức tiếp nhận thu nộp cần mở văn bản của hồ sơ Chờ duyệt để xử lý nghiệp vụ
        public static bool CanViewInternal(IPermissionService permissionService, string userId)
        {
            return permissionService.HasAnyPermission(userId, [PermissionConstants.FUNCTION_ARCHIVE_INTERNAL_VIEW, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE]);
        }

        // Hồ sơ không Đang lưu mà người xem thiếu quyền thì báo như không có hồ sơ
        public static void EnsureDossierVisible(KhoDbContext khoDbContext, IPermissionService permissionService, string userId, int dossierId)
        {
            var status = khoDbContext.ArchiveDossiers.Where(d => d.Id == dossierId).Select(d => (int?)d.Status).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            if (status != ArchiveConst.STATUS_ACTIVE && !CanViewInternal(permissionService, userId))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            }
        }

        // Như EnsureDossierVisible, theo hồ sơ chứa văn bản
        public static void EnsureDocumentVisible(KhoDbContext khoDbContext, IPermissionService permissionService, string userId, int documentId)
        {
            var dossierId = khoDbContext.ArchiveDocuments.Where(d => d.Id == documentId).Select(d => (int?)d.DossierId).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
            EnsureDossierVisible(khoDbContext, permissionService, userId, dossierId);
        }

        // Hồ sơ Đã hủy chỉ còn đặc tả và lịch sử, tệp và gói AIP đã xoá: mọi đường mở tệp phải báo hồ sơ đã huỷ
        public static void EnsureNotDestroyed(KhoDbContext khoDbContext, int dossierId)
        {
            if (khoDbContext.ArchiveDossiers.Any(d => d.Id == dossierId && d.Status == ArchiveConst.STATUS_DESTROYED))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorDossierDestroyed);
            }
        }

        // Nhóm và mọi nhóm con cháu của nó (lọc hồ sơ / văn bản theo nhóm gồm cả nhóm con)
        public static List<int> FindGroupWithDescendantIds(KhoDbContext khoDbContext, int groupId)
        {
            var fondsId = khoDbContext.FondsGroups.Where(g => g.Id == groupId).Select(g => (int?)g.FondsId).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupNotFound);
            var childrenByParent = khoDbContext.FondsGroups.Where(g => g.FondsId == fondsId && g.ParentId != null)
                .Select(g => new { g.Id, ParentId = g.ParentId!.Value }).AsEnumerable()
                .GroupBy(g => g.ParentId).ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());
            var result = new List<int> { groupId };
            for (var i = 0; i < result.Count; i++)
            {
                result.AddRange(childrenByParent.GetValueOrDefault(result[i]) ?? []);
            }
            return result;
        }

        // Đường dẫn nhóm từ nhóm gốc tới nhóm chứa hồ sơ (gồm nhóm đã xoá mềm để không đứt đường dẫn)
        public static List<ArchiveDossierGroupPathDto> FindGroupPath(KhoDbContext khoDbContext, int fondsId, int groupId)
        {
            var groups = khoDbContext.FondsGroups.IgnoreQueryFilters().Where(g => g.FondsId == fondsId)
                .Select(g => new { g.Id, g.ParentId, g.Name }).ToDictionary(g => g.Id);
            var groupPath = new List<ArchiveDossierGroupPathDto>();
            int? currentGroupId = groupId;
            while (currentGroupId is int id && groups.TryGetValue(id, out var group) && groupPath.Count <= groups.Count)
            {
                groupPath.Insert(0, new ArchiveDossierGroupPathDto { Id = group.Id, Name = group.Name });
                currentGroupId = group.ParentId;
            }
            return groupPath;
        }

        // Tên mã danh mục của các nhóm mã: (nhóm, mã) → tên
        public static Dictionary<(string Group, string Code), string> FindCodeNames(KhoDbContext khoDbContext, List<string> codeGroups)
        {
            return khoDbContext.PackageCodeValues.Where(c => codeGroups.Contains(c.CodeGroup))
                .Select(c => new { c.CodeGroup, c.Code, c.Name }).AsEnumerable()
                .GroupBy(c => (c.CodeGroup, c.Code)).ToDictionary(g => g.Key, g => g.First().Name);
        }

        // Tên của một mã trong nhóm mã; không có thì null
        public static string? FindCodeName(Dictionary<(string Group, string Code), string> codeNames, string? codeGroup, string? code)
        {
            return codeGroup != null && code != null && codeNames.TryGetValue((codeGroup, code), out var name) ? name : null;
        }
    }
}
