using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;

namespace kho.be.api.Controllers.Module.Core
{
    [Route("api/v{version:apiVersion}/core/notification")]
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
        public ApiResponse FindMyPaging([FromQuery] FindPagingMyNotificationDto dto)
        {
            try
            {
                return new(_notificationService.FindMyPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("my/unread-count")]
        public ApiResponse CountMyUnread()
        {
            try
            {
                return new(_notificationService.CountMyUnread());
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
                return new(await _notificationService.MarkRead(id));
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
                return new(await _notificationService.MarkAllRead());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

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
