using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Core.Dtos.Dashboard;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Core
{
    [Route("api/v{version:apiVersion}/core/dashboard")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class DashboardController : BaseController
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(ILogger<DashboardController> logger, IDashboardService dashboardService) : base(logger)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("summary")]
        [Permission(PermissionConstants.FUNCTION_DASHBOARD_VIEW)]
        public ApiResponse FindSummary()
        {
            try
            {
                return new(_dashboardService.FindSummary());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("attention")]
        [Permission(PermissionConstants.FUNCTION_DASHBOARD_VIEW)]
        public ApiResponse FindAttention()
        {
            try
            {
                return new(_dashboardService.FindAttention());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("activity")]
        [Permission(PermissionConstants.FUNCTION_DASHBOARD_VIEW)]
        public ApiResponse FindActivity([FromQuery] DashboardPeriodDto dto)
        {
            try
            {
                return new(_dashboardService.FindActivity(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("export")]
        [Permission(PermissionConstants.FUNCTION_DASHBOARD_VIEW)]
        public IActionResult ExportStatistics([FromQuery] DashboardPeriodDto dto)
        {
            try
            {
                var file = _dashboardService.ExportStatistics(dto);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
