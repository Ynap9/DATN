namespace kho.be.shared.HttpRequest.Error
{
    // Dải mã: căn bản 1–99 và 400–500, Auth 101–199, Core 201–299; nghiệp vụ kho: thu nộp 1001–1999, bảo quản 2001–2999,
    // sử dụng 3001–3999, huỷ / danh mục / báo cáo 4001–4999
    public static class ErrorCodes
    {
        public const int System = 1;
        public const int BadRequest = 400;
        public const int Unauthorized = 401;
        public const int NotFound = 404;
        public const int Found = 409;
        public const int ConcurrencyConflict = 423;
        public const int InternalServerError = 500;

        // Auth giữ số như web thi công để FE dùng chung ý nghĩa
        public const int AuthInvalidPassword = 101;
        public const int AuthErrorCreateUser = 102;
        public const int AuthErrorUserNotFound = 103;
        public const int AuthErrorCreateRole = 104;
        public const int AuthErrorRoleNotFound = 105;
        public const int AuthErrorUpdateUser = 106;
        public const int AuthErrorDeleteUser = 107;
        public const int AuthErrorChangePassword = 108;
        public const int AuthErrorSendAccountMailFailed = 110;

        public const int CoreErrorAuditLogNotFound = 201;
        public const int CoreErrorStorageNotConfigured = 208;
        public const int CoreErrorUploadFileFailed = 209;
        public const int CoreErrorDownloadFileFailed = 210;
        public const int CoreErrorBackgroundJobUnavailable = 211;
        public const int CoreErrorBackgroundTaskRunning = 212;
        public const int CoreErrorBackgroundTaskNotFound = 213;
        public const int CoreErrorNotificationNotFound = 214;
        public const int CoreErrorBackgroundTaskClosed = 215;
    }
}
