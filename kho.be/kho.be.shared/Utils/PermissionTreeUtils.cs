using kho.be.shared.Constants.Auth;

namespace kho.be.shared.Utils
{
    // Luật cây quyền thuần (không đọc DB): quyền được cấp gồm cả nút cha / con suy ra từ các nút đã chọn
    public static class PermissionTreeUtils
    {
        private class PermissionNode
        {
            public string Key { get; set; } = String.Empty;
            public string? ParentKey { get; set; }
            public bool IsChecked { get; set; }
            public List<PermissionNode> Children { get; set; } = [];
        }

        // Key được cấp sau khi suy theo cây: chọn cha là có mọi con, có đủ mọi con là có cha
        public static HashSet<string> ResolveGrantedKeys(List<(string Key, string? ParentKey)> permissions, IEnumerable<string> checkedKeys)
        {
            var checkedKeySet = checkedKeys.ToHashSet();
            var nodes = permissions
                .Select(p => new PermissionNode
                {
                    Key = p.Key,
                    ParentKey = p.ParentKey,
                    IsChecked = checkedKeySet.Contains(p.Key),
                }).ToList();

            var tree = TreeUtils.BuildTree(nodes, n => n.Key, n => n.ParentKey, n => n.Children);
            TreeUtils.SyncChecked(tree, n => n.Children, n => n.IsChecked, (n, isChecked) => n.IsChecked = isChecked);

            return nodes.Where(n => n.IsChecked).Select(n => n.Key).ToHashSet();
        }

        public static bool HasAnyPermission(List<(string Key, string? ParentKey)> permissions, List<string> grantedKeys, string[] requiredKeys)
        {
            var resolvedKeys = ResolveGrantedKeys(permissions, grantedKeys);
            return requiredKeys.Any(resolvedKeys.Contains);
        }

        // SuperAdmin bỏ qua kiểm quyền
        public static bool IsSuperAdmin(List<string> roleNames)
        {
            return roleNames.Contains(RoleConstants.ROLE_SUPER_ADMIN);
        }

        // Quản trị: SuperAdmin hoặc Quản trị kho; xem hết tác vụ nền và nhận thông báo lỗi tác vụ của mọi người
        public static bool IsAdmin(List<string> roleNames)
        {
            return IsSuperAdmin(roleNames) || roleNames.Contains(RoleConstants.ROLE_KHO_ADMIN);
        }
    }
}
