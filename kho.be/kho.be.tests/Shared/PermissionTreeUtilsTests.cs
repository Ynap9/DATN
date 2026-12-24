using kho.be.shared.Constants.Auth;
using kho.be.shared.Utils;

namespace kho.be.tests.Shared
{
    public class PermissionTreeUtilsTests
    {
        private static readonly List<(string Key, string? ParentKey)> Tree = [("Menu", null), ("View", "Menu"), ("Update", "Menu"), ("Other", null)];

        [Fact]
        public void ResolveGrantedKeys_ParentGrantsAllChildren()
        {
            Assert.Equal(["Menu", "Update", "View"], PermissionTreeUtils.ResolveGrantedKeys(Tree, ["Menu"]).Order());
        }

        [Fact]
        public void ResolveGrantedKeys_AllChildrenGrantParent()
        {
            Assert.Contains("Menu", PermissionTreeUtils.ResolveGrantedKeys(Tree, ["View", "Update"]));
        }

        [Fact]
        public void HasAnyPermission_OneChildDoesNotGrantSibling()
        {
            Assert.True(PermissionTreeUtils.HasAnyPermission(Tree, ["View"], ["View", "Other"]));
            Assert.False(PermissionTreeUtils.HasAnyPermission(Tree, ["View"], ["Update"]));
        }

        [Fact]
        public void IsAdmin_OnlySuperAdminAndKhoAdmin()
        {
            Assert.True(PermissionTreeUtils.IsAdmin([RoleConstants.ROLE_KHO_ADMIN]));
            Assert.False(PermissionTreeUtils.IsAdmin([RoleConstants.ROLE_ARCHIVE_LEADER]));
            Assert.False(PermissionTreeUtils.IsSuperAdmin([RoleConstants.ROLE_KHO_ADMIN]));
        }
    }
}
