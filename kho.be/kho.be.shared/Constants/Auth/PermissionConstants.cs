namespace kho.be.shared.Constants.Auth
{
    // Key Auth / Core giữ y chuỗi của web thi công để màn phân quyền FE dùng lại không phải đổi
    public static class PermissionConstants
    {
        public const string FUNCTION_KEY_PREFIX = "Function.";
        public const string VIEW_KEY_SUFFIX = ".View";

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
        public const string FUNCTION_SEARCH_INDEX_MANAGE = "Function.Core.SearchIndex.Manage";
        public const string FUNCTION_DASHBOARD_VIEW = "Function.Core.Dashboard.View";

        public const string MODULE_THU_NOP = "ThuNop";
        public const string MENU_THU_NOP = "Menu.ThuNop";
        public const string MENU_SUBMISSION_REGISTRATION = "Menu.ThuNop.Registration";
        public const string FUNCTION_REGISTRATION_SUBMIT = "Function.ThuNop.Registration.Submit";
        public const string FUNCTION_REGISTRATION_VIEW = "Function.ThuNop.Registration.View";
        public const string FUNCTION_REGISTRATION_REVIEW = "Function.ThuNop.Registration.Review";
        public const string FUNCTION_SUBMISSION_RECEIVE = "Function.ThuNop.Receive";
        public const string FUNCTION_SUBMISSION_APPROVE = "Function.ThuNop.Approve";
        public const string MENU_SUBMISSION_DUE = "Menu.ThuNop.Due";
        public const string FUNCTION_SUBMISSION_DUE_VIEW = "Function.ThuNop.Due.View";
        public const string FUNCTION_SUBMISSION_REPORT_VIEW = "Function.ThuNop.Report.View";

        public const string MODULE_BAO_QUAN = "BaoQuan";
        public const string MENU_BAO_QUAN = "Menu.BaoQuan";

        public const string MENU_FONDS = "Menu.BaoQuan.Fonds";
        public const string FUNCTION_FONDS_VIEW = "Function.BaoQuan.Fonds.View";
        public const string FUNCTION_FONDS_UPDATE = "Function.BaoQuan.Fonds.Update";
        public const string MENU_DOSSIER = "Menu.BaoQuan.Dossier";
        public const string MENU_DOCUMENT = "Menu.BaoQuan.Document";
        public const string FUNCTION_ARCHIVE_VIEW = "Function.BaoQuan.Archive.View";
        public const string FUNCTION_ARCHIVE_UPDATE = "Function.BaoQuan.Archive.Update";
        public const string FUNCTION_ARCHIVE_DUPLICATE = "Function.BaoQuan.Archive.Duplicate";
        public const string FUNCTION_ARCHIVE_IMPORT = "Function.BaoQuan.Archive.Import";
        public const string FUNCTION_ARCHIVE_INTERNAL_VIEW = "Function.BaoQuan.ArchiveInternal.View";
        public const string MENU_TOPIC = "Menu.BaoQuan.Topic";
        public const string FUNCTION_TOPIC_VIEW = "Function.BaoQuan.Topic.View";
        public const string FUNCTION_TOPIC_UPDATE = "Function.BaoQuan.Topic.Update";
        public const string MENU_INTEGRITY = "Menu.BaoQuan.Integrity";
        public const string FUNCTION_INTEGRITY_VIEW = "Function.BaoQuan.Integrity.View";
        public const string FUNCTION_INTEGRITY_UPDATE = "Function.BaoQuan.Integrity.Update";
        public const string MENU_STORAGE_MEDIUM = "Menu.BaoQuan.StorageMedium";
        public const string FUNCTION_STORAGE_MEDIUM_VIEW = "Function.BaoQuan.StorageMedium.View";
        public const string FUNCTION_STORAGE_MEDIUM_UPDATE = "Function.BaoQuan.StorageMedium.Update";
        public const string MENU_BACKUP = "Menu.BaoQuan.Backup";
        public const string FUNCTION_BACKUP_VIEW = "Function.BaoQuan.Backup.View";
        public const string FUNCTION_BACKUP_UPDATE = "Function.BaoQuan.Backup.Update";
        public const string MENU_SIGNATURE_CHECK = "Menu.BaoQuan.Signature";
        public const string FUNCTION_SIGNATURE_CHECK_VIEW = "Function.BaoQuan.Signature.View";
        public const string FUNCTION_SIGNATURE_CHECK_UPDATE = "Function.BaoQuan.Signature.Update";

        public const string MODULE_SU_DUNG = "SuDung";
        public const string MENU_SU_DUNG = "Menu.SuDung";
        public const string MENU_PUBLISH = "Menu.SuDung.Publish";
        public const string FUNCTION_PUBLISH_VIEW = "Function.SuDung.Publish.View";
        public const string FUNCTION_PUBLISH_PROPOSE = "Function.SuDung.Publish.Propose";
        public const string FUNCTION_PUBLISH_APPROVE = "Function.SuDung.Publish.Approve";
        public const string MENU_ACCESS_LOG = "Menu.SuDung.AccessLog";
        public const string FUNCTION_ACCESS_LOG_VIEW = "Function.SuDung.AccessLog.View";
        public const string MENU_SEARCH = "Menu.SuDung.Search";
        public const string FUNCTION_SEARCH = "Function.SuDung.Search";
        public const string MENU_READER = "Menu.SuDung.Reader";
        public const string FUNCTION_READER_VIEW = "Function.SuDung.Reader.View";
        public const string FUNCTION_READER_APPROVE = "Function.SuDung.Reader.Approve";
        public const string MENU_USAGE_REQUEST = "Menu.SuDung.Request";
        public const string FUNCTION_USAGE_REQUEST_CREATE = "Function.SuDung.Request.Create";
        public const string FUNCTION_USAGE_REQUEST_REVIEW = "Function.SuDung.Request.Review";
        public const string FUNCTION_USAGE_REQUEST_APPROVE = "Function.SuDung.Request.Approve";
        public const string FUNCTION_USAGE_REQUEST_STATE_APPROVE = "Function.SuDung.Request.StateApprove";
        public const string FUNCTION_COPY_ISSUE = "Function.SuDung.Copy.Issue";
        public const string FUNCTION_INFO_APPROVE = "Function.SuDung.Info.Approve";
        public const string MENU_TRACKING = "Menu.SuDung.Tracking";
        public const string FUNCTION_TRACKING_VIEW = "Function.SuDung.Tracking.View";
        public const string MENU_LEDGER = "Menu.SuDung.Ledger";
        public const string FUNCTION_LEDGER_VIEW = "Function.SuDung.Ledger.View";

        public const string MODULE_HUY = "Huy";
        public const string MENU_HUY = "Menu.Huy";
        public const string MENU_DISPOSAL_LIST = "Menu.Huy.DisposalList";
        public const string FUNCTION_DISPOSAL_LIST_VIEW = "Function.Huy.DisposalList.View";
        public const string FUNCTION_DISPOSAL_LIST_UPDATE = "Function.Huy.DisposalList.Update";
        public const string MENU_DISPOSAL = "Menu.Huy.Disposal";
        public const string FUNCTION_DISPOSAL_VIEW = "Function.Huy.Disposal.View";
        public const string FUNCTION_DISPOSAL_PROPOSE = "Function.Huy.Disposal.Propose";
        public const string FUNCTION_DISPOSAL_APPRAISE = "Function.Huy.Disposal.Appraise";
        public const string FUNCTION_DISPOSAL_DECIDE = "Function.Huy.Disposal.Decide";
        public const string FUNCTION_DISPOSAL_EXECUTE = "Function.Huy.Disposal.Execute";

        public const string MODULE_DANH_MUC = "DanhMuc";
        public const string MENU_DANH_MUC = "Menu.DanhMuc";

        public const string MENU_AGENCY = "Menu.DanhMuc.Agency";
        public const string FUNCTION_AGENCY_VIEW = "Function.DanhMuc.Agency.View";
        public const string FUNCTION_AGENCY_UPDATE = "Function.DanhMuc.Agency.Update";
        public const string MENU_DOCUMENT_TYPE = "Menu.DanhMuc.DocumentType";
        public const string FUNCTION_DOCUMENT_TYPE_VIEW = "Function.DanhMuc.DocumentType.View";
        public const string FUNCTION_DOCUMENT_TYPE_UPDATE = "Function.DanhMuc.DocumentType.Update";
        public const string MENU_RULE = "Menu.DanhMuc.Rule";
        public const string FUNCTION_RULE_VIEW = "Function.DanhMuc.Rule.View";
        public const string FUNCTION_RULE_UPDATE = "Function.DanhMuc.Rule.Update";
        public const string MENU_FORM_TEMPLATE = "Menu.DanhMuc.FormTemplate";
        public const string FUNCTION_FORM_TEMPLATE_VIEW = "Function.DanhMuc.FormTemplate.View";
        public const string FUNCTION_FORM_TEMPLATE_UPDATE = "Function.DanhMuc.FormTemplate.Update";

        public const string MODULE_DIGITAL_SIGNATURE = "DigitalSignature";

        public const string MENU_DIGITAL_SIGNATURE = "Menu.DigitalSignature";

        public const string MENU_TEMPLATE = "Menu.DigitalSignature.Template";
        public const string FUNCTION_TEMPLATE_VIEW = "Function.DigitalSignature.Template.View";
        public const string FUNCTION_TEMPLATE_CREATE = "Function.DigitalSignature.Template.Create";
        public const string FUNCTION_TEMPLATE_UPDATE = "Function.DigitalSignature.Template.Update";
        public const string FUNCTION_TEMPLATE_DELETE = "Function.DigitalSignature.Template.Delete";

        public const string MENU_SIGNING_BATCH = "Menu.DigitalSignature.SigningBatch";
        public const string FUNCTION_SIGNING_BATCH_VIEW = "Function.DigitalSignature.SigningBatch.View";
        public const string FUNCTION_SIGNING_BATCH_CREATE = "Function.DigitalSignature.SigningBatch.Create";
        public const string FUNCTION_SIGNING_BATCH_SIGN = "Function.DigitalSignature.SigningBatch.Sign";
        public const string FUNCTION_SIGNING_BATCH_DELETE = "Function.DigitalSignature.SigningBatch.Delete";

        public const string FUNCTION_DIGITAL_SIGNATURE_VERIFY = "Function.DigitalSignature.Verify";
        public const string FUNCTION_SYSTEM_SIGN = "Function.DigitalSignature.SystemSign";

        public const string MODULE_PACKAGING = "Packaging";

        public const string MENU_PACKAGING = "Menu.Packaging";

        public const string MENU_PACKAGE_CONFIG = "Menu.Packaging.Config";
        public const string FUNCTION_PACKAGE_CONFIG_VIEW = "Function.Packaging.Config.View";

        public const string MENU_PACKAGE_BUILD = "Menu.Packaging.Package";
        public const string FUNCTION_PACKAGE_BUILD = "Function.Packaging.Package.Build";
    }
}
