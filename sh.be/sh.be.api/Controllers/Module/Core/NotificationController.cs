using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sh.be.api.Attributes;
using sh.be.api.Base;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.shared.Constants.Versioning;
using sh.be.shared.HttpRequest;

namespace sh.be.api.Controllers.Module.Core
{
    // Mọi người đã đăng nhập, không key quyền; chỉ thao tác trên thông báo của chính mình
    [Route("api/v{version:apiVersion}/core/notification")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class NotificationController : BaseController
    {
        private readonly INotificationService _notificationService;
        public NotificationController(ILogger<NotificationController> logger, INotificationService notificationService) : base(logger)
        {
            _notificationService = notificationService;
        }

        [HttpGet("my/paging")]
        public async Task<ApiResponse> FindMyPaging([FromQuery] FindPagingMyNotificationDto dto)
        {
            try
            {
                var data = await _notificationService.FindMyPaging(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("my/unread-count")]
        public async Task<ApiResponse> CountMyUnread()
        {
            try
            {
                var data = await _notificationService.CountMyUnread();
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/read")]
        public async Task<ApiResponse> MarkRead([FromRoute] int id)
        {
            try
            {
                var data = await _notificationService.MarkRead(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("my/read-all")]
        public async Task<ApiResponse> MarkAllRead()
        {
            try
            {
                var data = await _notificationService.MarkAllRead();
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/returned-submissions")]
        public async Task<ApiResponse> FindReturnedSubmissions([FromRoute] int id)
        {
            try
            {
                var data = await _notificationService.FindReturnedSubmissions(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // Phát thông báo tay để kiểm (gom tin, câu theo vai trò, SignalR); chỉ có khi chạy Development
        [HttpPost("dev-notify")]
        [DevelopmentOnly]
        public async Task<ApiResponse> DevNotify([FromBody] NotifyRequestDto dto)
        {
            try
            {
                await _notificationService.NotifyAsync(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
