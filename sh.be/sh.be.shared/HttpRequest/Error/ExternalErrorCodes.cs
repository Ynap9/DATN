namespace sh.be.shared.HttpRequest.Error
{
    // Mã lỗi do bên thứ 3 trả về (SQL Server, Google, HTTP); khác ErrorCodes là mã của hệ thống trả cho FE
    public static class ExternalErrorCodes
    {
        // SQL Server: SqlException.Number
        public const int SqlDeadlock = 1205;
        public const int SqlLockTimeout = 1222;
        public const int SqlUniqueIndexViolation = 2601;
        public const int SqlUniqueConstraintViolation = 2627;

        // Google OAuth: tham số error khi người dùng bấm Huỷ ở màn cấp quyền
        public const string GoogleAccessDenied = "access_denied";

        // HTTP: từ mã này trở lên là lỗi phía máy chủ bên thứ 3, được phép thử lại
        public const int HttpServerError = 500;
        public const int HttpTooManyRequests = 429;
    }
}
