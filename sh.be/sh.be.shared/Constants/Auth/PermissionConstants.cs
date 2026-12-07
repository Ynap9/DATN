namespace sh.be.shared.Constants.Auth
{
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

        public const string MODULE_CONSTRUCTION = "Construction";

        public const string MENU_CONSTRUCTION = "Menu.Construction";

        public const string MENU_DOCUMENT_TYPE = "Menu.Construction.DocumentType";
        public const string FUNCTION_DOCUMENT_TYPE_VIEW = "Function.Construction.DocumentType.View";
        public const string FUNCTION_DOCUMENT_TYPE_CREATE = "Function.Construction.DocumentType.Create";
        public const string FUNCTION_DOCUMENT_TYPE_UPDATE = "Function.Construction.DocumentType.Update";
        public const string FUNCTION_DOCUMENT_TYPE_DELETE = "Function.Construction.DocumentType.Delete";

        public const string MENU_DOCUMENT_FIELD = "Menu.Construction.DocumentField";
        public const string FUNCTION_DOCUMENT_FIELD_VIEW = "Function.Construction.DocumentField.View";
        public const string FUNCTION_DOCUMENT_FIELD_CREATE = "Function.Construction.DocumentField.Create";
        public const string FUNCTION_DOCUMENT_FIELD_UPDATE = "Function.Construction.DocumentField.Update";
        public const string FUNCTION_DOCUMENT_FIELD_DELETE = "Function.Construction.DocumentField.Delete";

        public const string MENU_PROJECT = "Menu.Construction.Project";
        public const string FUNCTION_PROJECT_VIEW = "Function.Construction.Project.View";
        public const string FUNCTION_PROJECT_CREATE = "Function.Construction.Project.Create";
        public const string FUNCTION_PROJECT_UPDATE = "Function.Construction.Project.Update";
        public const string FUNCTION_PROJECT_DELETE = "Function.Construction.Project.Delete";
        public const string FUNCTION_PROJECT_DEADLINE = "Function.Construction.Project.Deadline";
        public const string FUNCTION_PROJECT_ACCEPT = "Function.Construction.Project.Accept";

        public const string MENU_PROJECT_CONFIG = "Menu.Construction.ProjectConfig";
        public const string FUNCTION_PROJECT_CONFIG_VIEW = "Function.Construction.ProjectConfig.View";
        public const string FUNCTION_PROJECT_CONFIG_CREATE = "Function.Construction.ProjectConfig.Create";
        public const string FUNCTION_PROJECT_CONFIG_UPDATE = "Function.Construction.ProjectConfig.Update";
        public const string FUNCTION_PROJECT_CONFIG_DELETE = "Function.Construction.ProjectConfig.Delete";

        public const string MENU_SUBMISSION = "Menu.Construction.Submission";
        public const string FUNCTION_SUBMISSION_VIEW = "Function.Construction.Submission.View";
        public const string FUNCTION_SUBMISSION_IMPORT = "Function.Construction.Submission.Import";
        public const string FUNCTION_SUBMISSION_CHECK = "Function.Construction.Submission.Check";
        public const string FUNCTION_SUBMISSION_QA = "Function.Construction.Submission.Qa";
        public const string FUNCTION_SUBMISSION_QA_STATS = "Function.Construction.Submission.QaStats";
        public const string FUNCTION_SUBMISSION_PROGRESS_STATS = "Function.Construction.Submission.ProgressStats";
        public const string FUNCTION_SUBMISSION_DELETE = "Function.Construction.Submission.Delete";
        public const string FUNCTION_SUBMISSION_EXPORT = "Function.Construction.Submission.Export";
        public const string FUNCTION_SUBMISSION_ASSIGN_QA = "Function.Construction.Submission.AssignQa";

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

        public const string MODULE_PACKAGING = "Packaging";

        public const string MENU_PACKAGING = "Menu.Packaging";

        public const string MENU_PACKAGE_CONFIG = "Menu.Packaging.Config";
        public const string FUNCTION_PACKAGE_CONFIG_VIEW = "Function.Packaging.Config.View";

        public const string MENU_PACKAGE_BUILD = "Menu.Packaging.Package";
        public const string FUNCTION_PACKAGE_BUILD = "Function.Packaging.Package.Build";

        public const string MODULE_OPERATION = "Operation";

        public const string MENU_OPERATION = "Menu.Operation";
        public const string FUNCTION_DASHBOARD_VIEW = "Function.Operation.Dashboard.View";

        public const string MENU_OPERATION_STAFF_GROUP = "Menu.Operation.StaffGroup";
        public const string FUNCTION_STAFF_GROUP_MANAGE = "Function.Operation.StaffGroup.Manage";

        public const string MENU_OPERATION_PROJECT_MEMBER = "Menu.Operation.ProjectMember";
        public const string FUNCTION_PROJECT_MEMBER_MANAGE = "Function.Operation.ProjectMember.Manage";
        public const string FUNCTION_PRICE_MANAGE_COMPANY = "Function.Operation.Price.ManageCompany";
        public const string FUNCTION_PRICE_MANAGE_ACTUAL = "Function.Operation.Price.ManageActual";

        public const string MENU_OPERATION_ASSIGNMENT = "Menu.Operation.Assignment";
        public const string FUNCTION_ASSIGNMENT_MANAGE = "Function.Operation.Assignment.Manage";
        public const string FUNCTION_ASSIGNMENT_VIEW_OWN = "Function.Operation.Assignment.ViewOwn";
        public const string FUNCTION_ASSIGNMENT_VIEW_ALL_SUBMISSION = "Function.Operation.Assignment.ViewAllSubmission";
        public const string FUNCTION_BONUS_POOL_VIEW = "Function.Operation.BonusPool.View";
        public const string FUNCTION_WAGE_VIEW = "Function.Operation.Wage.View";

        public const string MODULE_AI = "Ai";

        public const string MENU_AI = "Menu.Ai";

        public const string MENU_AI_PROVIDER = "Menu.Ai.Provider";
        public const string FUNCTION_AI_PROVIDER_VIEW = "Function.Ai.Provider.View";
        public const string FUNCTION_AI_PROVIDER_CREATE = "Function.Ai.Provider.Create";
        public const string FUNCTION_AI_PROVIDER_UPDATE = "Function.Ai.Provider.Update";
        public const string FUNCTION_AI_PROVIDER_DELETE = "Function.Ai.Provider.Delete";
        public const string FUNCTION_AI_PROVIDER_DOWNLOAD_API_KEY = "Function.Ai.Provider.DownloadApiKey";

        public const string MENU_AI_PROMPT_TEMPLATE = "Menu.Ai.PromptTemplate";
        public const string FUNCTION_AI_PROMPT_TEMPLATE_VIEW = "Function.Ai.PromptTemplate.View";
        public const string FUNCTION_AI_PROMPT_TEMPLATE_UPDATE = "Function.Ai.PromptTemplate.Update";
        public const string FUNCTION_AI_PROMPT_TEMPLATE_PUBLISH = "Function.Ai.PromptTemplate.Publish";

        public const string FUNCTION_AI_PROJECT_CONFIG_VIEW = "Function.Ai.ProjectConfig.View";
        public const string FUNCTION_AI_PROJECT_CONFIG_UPDATE = "Function.Ai.ProjectConfig.Update";
        public const string FUNCTION_AI_OCR_PREVIEW = "Function.Ai.Ocr.Preview";
        public const string FUNCTION_AI_OCR_RUN = "Function.Ai.Ocr.Run";
    }
}
