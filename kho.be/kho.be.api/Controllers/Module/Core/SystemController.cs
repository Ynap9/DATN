using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.applications.Module.Core.Interfaces;

namespace kho.be.api.Controllers.Module.Core
{
    [Route("api/v{version:apiVersion}/core/system")]
    [ApiVersion(ApiVersionConstants.V1)]
    public class SystemController : BaseController
    {
        private readonly ISystemHealthService _systemHealthService;

        public SystemController(ILogger<SystemController> logger, ISystemHealthService systemHealthService) : base(logger)
        {
            _systemHealthService = systemHealthService;
        }

        [HttpGet("health")]
        [AllowAnonymous]
        public async Task<ApiResponse> Health()
        {
            try
            {
                return new(await _systemHealthService.Check());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
