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
    [Route("api/v{version:apiVersion}/core/signalr")]
    [ApiVersion(ApiVersionConstants.V1)]
    public class SignalRController : BaseController
    {
        private readonly ISignalRService _signalRService;

        public SignalRController(ILogger<SignalRController> logger, ISignalRService signalRService) : base(logger)
        {
            _signalRService = signalRService;
        }

        [HttpGet("connection")]
        [AllowAnonymous]
        public ApiResponse CheckConnection()
        {
            try
            {
                return new(_signalRService.CheckConnection());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("ping")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<ApiResponse> Ping()
        {
            try
            {
                return new(await _signalRService.Ping());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
