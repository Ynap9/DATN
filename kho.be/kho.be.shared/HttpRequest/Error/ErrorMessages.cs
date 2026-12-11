namespace kho.be.shared.HttpRequest.Error
{
    public static class ErrorMessages
    {
        private const string UnknownError = "Unknown error";

        private static readonly Dictionary<int, string> _message = new()
        {
            { ErrorCodes.System, "System error" },
            { ErrorCodes.BadRequest, "Bad request" },
            { ErrorCodes.Unauthorized, "Unauthorized" },
            { ErrorCodes.NotFound, "Not found" },
            { ErrorCodes.Found, "Found" },
            { ErrorCodes.ConcurrencyConflict, "Thao tác đang trùng với người khác, vui lòng thử lại" },
            { ErrorCodes.InternalServerError, "Internal server error" },

            { ErrorCodes.AuthErrorUserNotFound, "User không tồn tại" },
            { ErrorCodes.AuthErrorRoleNotFound, "Role không tồn tại" },
            { ErrorCodes.AuthInvalidPassword, "Mật khẩu không đúng" },
            { ErrorCodes.AuthErrorCreateUser, "Lỗi tạo user" },
            { ErrorCodes.AuthErrorCreateRole, "Lỗi tạo role" },
            { ErrorCodes.AuthErrorUpdateUser, "Lỗi cập nhật user" },
            { ErrorCodes.AuthErrorDeleteUser, "Lỗi xóa user" },
            { ErrorCodes.AuthErrorChangePassword, "Lỗi đổi mật khẩu" },
            { ErrorCodes.AuthErrorSendAccountMailFailed, "Đã tạo tài khoản nhưng không gửi được mail thông tin đăng nhập, hãy kiểm tra cấu hình mail" },

            { ErrorCodes.CoreErrorAuditLogNotFound, "Audit log không tồn tại" },
            { ErrorCodes.CoreErrorStorageNotConfigured, "Chưa cấu hình kho lưu trữ file" },
            { ErrorCodes.CoreErrorUploadFileFailed, "Không tải được file lên kho lưu trữ" },
            { ErrorCodes.CoreErrorDownloadFileFailed, "Không đọc được file từ kho lưu trữ" },
            { ErrorCodes.CoreErrorBackgroundJobUnavailable, "Hệ thống xử lý nền đang tắt, hãy thử lại sau" },
            { ErrorCodes.CoreErrorBackgroundTaskRunning, "Đối tượng đang có tác vụ chạy" },
            { ErrorCodes.CoreErrorBackgroundTaskNotFound, "Tác vụ nền không tồn tại" },
            { ErrorCodes.CoreErrorNotificationNotFound, "Thông báo không tồn tại" },
            { ErrorCodes.CoreErrorBackgroundTaskClosed, "Tác vụ đã bị chốt" },
        };

        public static string GetMessage(int code)
        {
            return _message.TryGetValue(code, out var message) ? message : UnknownError;
        }
    }
}
