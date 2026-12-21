using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Usage.Dtos.Tracking;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Usage
{
    [Route("api/v{version:apiVersion}/usage/tracking")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class TrackingController : BaseController
    {
        private readonly ITrackingService _trackingService;

        public TrackingController(ILogger<TrackingController> logger, ITrackingService trackingService) : base(logger)
        {
            _trackingService = trackingService;
        }

        [HttpGet]
        [Permission(PermissionConstants.FUNCTION_TRACKING_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingTrackingDto dto)
        {
            try
            {
                return new(_trackingService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
