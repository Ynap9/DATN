using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;

namespace kho.be.api.Controllers.Module.DigitalSignature
{
    [Route("api/v{version:apiVersion}/digital-signature/system-signing")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SystemSigningController : BaseController
    {
        private readonly ISystemSigningService _systemSigningService;
        public SystemSigningController(ILogger<SystemSigningController> logger, ISystemSigningService systemSigningService) : base(logger)
        {
            _systemSigningService = systemSigningService;
        }

        [HttpGet("accession/{accessionId:int}/summary")]
        [Permission(PermissionConstants.FUNCTION_SYSTEM_SIGN)]
        public ApiResponse FindAccessionSummary([FromRoute] int accessionId)
        {
            try
            {
                var data = _systemSigningService.FindAccessionSummary(accessionId);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("accession")]
        [Permission(PermissionConstants.FUNCTION_SYSTEM_SIGN)]
        public ApiResponse CreateForAccession([FromBody] CreateAccessionSigningBatchDto dto)
        {
            try
            {
                var data = _systemSigningService.CreateForAccession(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
