using kho.be.applications.Module.Auth.Dtos.Permission;

namespace kho.be.applications.Module.Auth.Interfaces
{
    public interface IPermissionService
    {
        List<GetListPermissionDto> GetListPermission();
        bool HasAnyPermission(string userId, string[] permissionKeys);
        List<string> GetRoleNames(string userId);
        bool IsAdmin(string userId);
        bool IsSuperAdmin(string userId);
        bool CanViewInternalArchive(string userId);
        void EnsureDossierVisible(string userId, int dossierId);
        void EnsureDocumentVisible(string userId, int documentId);
        void EnsureDossierNotDestroyed(int dossierId);

        List<string> FindUserIdsWithPermission(string permissionKey);
    }
}
