using kho.be.api.Controllers.Module.Archive;
using kho.be.api.Controllers.Module.Auth;
using kho.be.api.Controllers.Module.Core;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Archive;
using kho.be.shared.HttpRequest;
using kho.be.shared.HttpRequest.Error;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace kho.be.api.Filters
{
    // Khoá ghi khi đang sao lưu (TT05 Đ30.3e): còn lượt Đang chạy thì mọi yêu cầu thêm / sửa / xoá trả mã 2451. Cho qua yêu cầu đọc, màn sao lưu,
    // đăng nhập / đăng xuất và hai API đánh dấu đã đọc thông báo. Trạng thái khoá nhớ tạm vài giây để không truy vấn CSDL ở mọi yêu cầu
    public class BackupLockFilter : IAsyncActionFilter
    {
        private static readonly HashSet<string> ReadMethods = new(StringComparer.OrdinalIgnoreCase) { HttpMethods.Get, HttpMethods.Head, HttpMethods.Options };
        private static readonly HashSet<string> NotificationReadActions = [nameof(NotificationController.MarkRead), nameof(NotificationController.MarkAllRead)];
        private static readonly object CacheLock = new();
        private static DateTime _cachedUntilUtc = DateTime.MinValue;
        private static bool _cachedLocked;

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (IsExempt(context) || !IsLocked(context.HttpContext))
            {
                await next();
                return;
            }
            context.Result = new OkObjectResult(new ApiResponse(StatusCodeE.Error, null, ErrorCodes.BackupErrorLocked,
                ErrorMessages.GetMessage(ErrorCodes.BackupErrorLocked)));
        }

        // Lượt vừa tạo / vừa xong đổi trạng thái khoá ngay, không chờ hết hạn nhớ tạm
        public static void ResetCache()
        {
            lock (CacheLock)
            {
                _cachedUntilUtc = DateTime.MinValue;
            }
        }

        private static bool IsExempt(ActionExecutingContext context)
        {
            if (ReadMethods.Contains(context.HttpContext.Request.Method) || context.ActionDescriptor is not ControllerActionDescriptor action)
            {
                return true;
            }
            var controller = action.ControllerTypeInfo.AsType();
            return controller == typeof(BackupController) || controller == typeof(AuthorizationController)
                || (controller == typeof(NotificationController) && NotificationReadActions.Contains(action.ActionName));
        }

        private static bool IsLocked(HttpContext httpContext)
        {
            var now = DateTime.UtcNow;
            lock (CacheLock)
            {
                if (now < _cachedUntilUtc)
                {
                    return _cachedLocked;
                }
            }
            var locked = httpContext.RequestServices.GetRequiredService<IBackupService>().IsWriteLocked();
            lock (CacheLock)
            {
                _cachedLocked = locked;
                _cachedUntilUtc = now.AddSeconds(BackupConst.LOCK_CACHE_SECONDS);
            }
            return locked;
        }
    }
}
