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
    [Route("api/v{version:apiVersion}/core/background-job")]
    [ApiVersion(ApiVersionConstants.V1)]
    public class BackgroundJobController : BaseController
    {
        private readonly IBackgroundJobService _backgroundJobService;

        public BackgroundJobController(ILogger<BackgroundJobController> logger, IBackgroundJobService backgroundJobService) : base(logger)
        {
            _backgroundJobService = backgroundJobService;
        }

        [HttpGet("connection")]
        [AllowAnonymous]
        public ApiResponse CheckConnection()
        {
            try
            {
                return new(_backgroundJobService.CheckConnection());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
