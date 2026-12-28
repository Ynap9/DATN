using kho.be.shared.HttpRequest;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace kho.be.api.Base
{
    [ApiController]
    public class BaseController : Controller
    {
        private readonly ILogger<BaseController> _logger;

        public BaseController(ILogger<BaseController> logger)
        {
            _logger = logger;
        }

        // Đổi lỗi thành ApiResponse Status = 0: lỗi nghiệp vụ giữ mã và câu của nó, deadlock báo thử lại, lỗi khác ẩn chi tiết
        [NonAction]
        public ApiResponse OkException(Exception ex)
        {
            var request = HttpContext.Request;
            // Không ghi từ khoá người dùng tìm vào log
            var query = request.Query.Where(q => !q.Key.Equals(nameof(BaseRequestPagingDto.Keyword), StringComparison.OrdinalIgnoreCase));
            var errStr = $"Path = {request.Path}, Query = {JsonSerializer.Serialize(query)}";
            int errorCode;
            string message;
            if (ex is UserFriendlyException userFriendlyException)
            {
                errorCode = userFriendlyException.ErrorCode;
                message = userFriendlyException.Message;
            }
            else if (IsDeadlockVictim(ex))
            {
                errorCode = ErrorCodes.ConcurrencyConflict;
                message = ErrorMessages.GetMessage(errorCode);
            }
            else if (ex is DbUpdateException or InvalidOperationException)
            {
                errorCode = ErrorCodes.InternalServerError;
                message = ex.InnerException?.Message ?? ex.Message;
            }
            else
            {
                errorCode = ErrorCodes.InternalServerError;
                message = ErrorMessages.GetMessage(errorCode);
            }
            _logger.LogError(ex, $"{ex.GetType()}: {errStr}, ErrorCode = {errorCode}, Message = {message}");
            return new ApiResponse(StatusCodeE.Error, null, errorCode, message);
        }

        // SQL Server chọn request này làm nạn nhân deadlock (1205, có thể nằm trong DbUpdateException): giao dịch đã rollback, báo thử lại thay vì lỗi hệ thống
        private static bool IsDeadlockVictim(Exception ex)
        {
            for (var current = ex; current != null; current = current.InnerException)
            {
                if (current is SqlException { Number: ExternalErrorCodes.SqlDeadlock })
                {
                    return true;
                }
            }
            return false;
        }
    }
}
