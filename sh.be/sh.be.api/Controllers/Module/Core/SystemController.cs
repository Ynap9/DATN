using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sh.be.api.Base;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.shared.Constants.Versioning;
using sh.be.shared.HttpRequest;

namespace sh.be.api.Controllers.Module.Core
{
    [Route("api/v{version:apiVersion}/core/system")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    public class SystemController : BaseController
    {
        private readonly ISystemHealthService _systemHealthService;
        public SystemController(ILogger<SystemController> logger, ISystemHealthService systemHealthService) : base(logger)
        {
            _systemHealthService = systemHealthService;
        }

        // Công khai cho công cụ giám sát (Grafana, Uptime Kuma…); chỉ trả tên thành phần, trạng thái, thời gian, câu mô tả chung
        [HttpGet("health")]
        [AllowAnonymous]
        public async Task<ApiResponse> Health()
        {
            try
            {
                var data = await _systemHealthService.Check();
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
