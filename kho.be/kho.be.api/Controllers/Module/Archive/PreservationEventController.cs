using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.PreservationEvent;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    [Route("api/v{version:apiVersion}/archive/event")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class PreservationEventController : BaseController
    {
        private readonly IPreservationEventService _preservationEventService;

        public PreservationEventController(ILogger<PreservationEventController> logger, IPreservationEventService preservationEventService) : base(logger)
        {
            _preservationEventService = preservationEventService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindByDossier([FromQuery] FindPagingPreservationEventDto dto)
        {
            try
            {
                return new(_preservationEventService.FindByDossier(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
