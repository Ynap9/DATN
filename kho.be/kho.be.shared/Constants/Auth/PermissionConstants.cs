namespace kho.be.shared.Constants.Auth
{
    // Key Auth / Core giữ y chuỗi của web thi công để màn phân quyền FE dùng lại không phải đổi
    public static class PermissionConstants
    {
        public const string MODULE_AUTH = "Auth";

        public const string MENU_AUTH = "Menu.Auth";

        public const string MENU_USER = "Menu.Auth.User";
        public const string FUNCTION_USER_VIEW = "Function.Auth.User.View";
        public const string FUNCTION_USER_CREATE = "Function.Auth.User.Create";
        public const string FUNCTION_USER_UPDATE = "Function.Auth.User.Update";
        public const string FUNCTION_USER_DELETE = "Function.Auth.User.Delete";

        public const string MENU_ROLE = "Menu.Auth.Role";
        public const string FUNCTION_ROLE_VIEW = "Function.Auth.Role.View";
        public const string FUNCTION_ROLE_CREATE = "Function.Auth.Role.Create";
        public const string FUNCTION_ROLE_UPDATE = "Function.Auth.Role.Update";
        public const string FUNCTION_ROLE_DELETE = "Function.Auth.Role.Delete";
        public const string FUNCTION_ROLE_ASSIGN_PERMISSION = "Function.Auth.Role.AssignPermission";

        public const string MENU_PERMISSION = "Menu.Auth.Permission";
        public const string FUNCTION_PERMISSION_VIEW = "Function.Auth.Permission.View";

        public const string MODULE_CORE = "Core";

        public const string MENU_CORE = "Menu.Core";

        public const string MENU_AUDIT_LOG = "Menu.Core.AuditLog";
        public const string FUNCTION_AUDIT_LOG_VIEW = "Function.Core.AuditLog.View";

        public const string FUNCTION_BACKGROUND_TASK_VIEW = "Function.Core.BackgroundTask.View";

        public const string MODULE_THU_NOP = "ThuNop";
        public const string MENU_THU_NOP = "Menu.ThuNop";

        public const string MODULE_BAO_QUAN = "BaoQuan";
        public const string MENU_BAO_QUAN = "Menu.BaoQuan";

        public const string MODULE_SU_DUNG = "SuDung";
        public const string MENU_SU_DUNG = "Menu.SuDung";

        public const string MODULE_HUY = "Huy";
        public const string MENU_HUY = "Menu.Huy";

        public const string MODULE_DANH_MUC = "DanhMuc";
        public const string MENU_DANH_MUC = "Menu.DanhMuc";
    }
}
