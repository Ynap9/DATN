using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sh.be.api.Attributes;
using sh.be.api.Base;
using sh.be.applications.Module.Core.Dtos.BackgroundTask;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Versioning;
using sh.be.shared.HttpRequest;

namespace sh.be.api.Controllers.Module.Core
{
    [Route("api/v{version:apiVersion}/core/background-task")]
    [ApiController]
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
        public async Task<ApiResponse> FindPaging([FromQuery] FindPagingBackgroundTaskDto dto)
        {
            try
            {
                var data = await _backgroundTaskService.FindPaging(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW)]
        public async Task<ApiResponse> FindById([FromRoute] int id)
        {
            try
            {
                var data = await _backgroundTaskService.FindById(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("dev-delay")]
        [DevelopmentOnly]
        [Permission(PermissionConstants.FUNCTION_BACKGROUND_TASK_VIEW)]
        public async Task<ApiResponse> CreateDevDelay([FromBody] CreateDevDelayBackgroundTaskDto dto)
        {
            try
            {
                var data = await _backgroundTaskService.CreateDevDelayAsync(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
