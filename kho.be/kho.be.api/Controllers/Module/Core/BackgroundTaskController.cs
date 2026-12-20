using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.applications.Module.Core.Dtos.BackgroundTask;
using kho.be.applications.Module.Core.Interfaces;

namespace kho.be.api.Controllers.Module.Core
{
    [Route("api/v{version:apiVersion}/core/background-task")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class BackgroundTaskController : BaseController
    {
        private readonly IBackgroundTaskService _backgroundTaskService;

        public BackgroundTaskController(ILogger<BackgroundTaskController> logger, IBackgroundTaskService backgroundTaskService) : base(logger)
        {
            _backgroundTaskService = backgroundTaskService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingBackgroundTaskDto dto)
        {
            try
            {
                return new(_backgroundTaskService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // Người ký văn bản hệ thống theo dõi tiến độ chuẩn bị lô ký; người không phải Admin chỉ xem được tác vụ của chính mình
        [HttpGet("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW, PermissionConstants.FUNCTION_SYSTEM_SIGN)]
        public ApiResponse FindById([FromRoute] int id)
        {
            try
            {
                return new(_backgroundTaskService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("dev-delay")]
        [DevelopmentOnly]
        [Permission(PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW)]
        public ApiResponse CreateDevDelay([FromBody] CreateDevDelayBackgroundTaskDto dto)
        {
            try
            {
                return new(_backgroundTaskService.CreateDevDelay(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
