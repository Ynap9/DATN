using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sh.be.api.Attributes;
using sh.be.api.Base;
using sh.be.applications.Module.Operation.Dtos.Dashboard;
using sh.be.applications.Module.Operation.Interfaces.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Versioning;
using sh.be.shared.HttpRequest;

namespace sh.be.api.Controllers.Module.Operation
{
    [Route("api/v{version:apiVersion}/operation/dashboard")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class DashboardController : BaseController
    {
        private readonly IDashboardService _dashboardService;
        public DashboardController(ILogger<DashboardController> logger, IDashboardService dashboardService) : base(logger)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("admin")]
        [Permission(PermissionConstants.FUNCTION_DASHBOARD_VIEW)]
        public async Task<ApiResponse> FindAdmin([FromQuery] FindDashboardDto dto)
        {
            try
            {
                var data = await _dashboardService.FindAdmin(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("leader")]
        [Permission(PermissionConstants.FUNCTION_ASSIGNMENT_MANAGE)]
        public async Task<ApiResponse> FindLeader([FromQuery] FindLeaderDashboardDto dto)
        {
            try
            {
                var data = await _dashboardService.FindLeader(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("data")]
        [Permission(PermissionConstants.FUNCTION_ASSIGNMENT_VIEW_OWN)]
        public async Task<ApiResponse> FindData([FromQuery] FindDashboardDto dto)
        {
            try
            {
                var data = await _dashboardService.FindData(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("qa")]
        [Permission(PermissionConstants.FUNCTION_ASSIGNMENT_VIEW_OWN)]
        public async Task<ApiResponse> FindQa([FromQuery] FindDashboardDto dto)
        {
            try
            {
                var data = await _dashboardService.FindQa(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
