using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.api.Base;
using kho.be.applications.Module.DigitalSignature.Dtos.Plugin;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;

namespace kho.be.api.Controllers.Module.DigitalSignature
{
    [Route("api/v{version:apiVersion}/digital-signature/plugin")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class PluginController : BaseController
    {
        private readonly IPluginService _pluginService;
        public PluginController(ILogger<PluginController> logger, IPluginService pluginService) : base(logger)
        {
            _pluginService = pluginService;
        }

        [HttpGet("version")]
        public ApiResponse CheckVersion([FromQuery] CheckPluginVersionDto dto)
        {
            try
            {
                var data = _pluginService.CheckVersion(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("setup")]
        public ApiResponse GetSetup()
        {
            try
            {
                var data = _pluginService.GetSetup();
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("setup/content")]
        public IActionResult GetSetupContent()
        {
            try
            {
                var file = _pluginService.GetSetupContent();
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
