using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sh.be.api.Attributes;
using sh.be.api.Base;
using sh.be.applications.Module.DigitalSignature.Dtos.Tool;
using sh.be.applications.Module.DigitalSignature.Interfaces.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.Constants.Versioning;
using sh.be.shared.HttpRequest;

namespace sh.be.api.Controllers.Module.DigitalSignature
{
    [Route("api/v{version:apiVersion}/digital-signature")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SignatureToolController : BaseController
    {
        private readonly ISignatureToolService _signatureToolService;
        public SignatureToolController(ILogger<SignatureToolController> logger, ISignatureToolService signatureToolService) : base(logger)
        {
            _signatureToolService = signatureToolService;
        }

        [HttpPost("verify")]
        [Permission(PermissionConstants.FUNCTION_DIGITAL_SIGNATURE_VERIFY)]
        [RequestSizeLimit(SigningBatchConst.MAX_UPLOAD_BYTES)]
        [RequestFormLimits(MultipartBodyLengthLimit = SigningBatchConst.MAX_UPLOAD_BYTES)]
        public async Task<ApiResponse> Verify([FromForm] VerifySignatureDto dto, CancellationToken cancellationToken)
        {
            try
            {
                var data = await _signatureToolService.Verify(dto, cancellationToken);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("diagnostics")]
        [Permission(PermissionConstants.FUNCTION_DIGITAL_SIGNATURE_VERIFY)]
        public async Task<ApiResponse> Diagnose(CancellationToken cancellationToken)
        {
            try
            {
                var data = await _signatureToolService.Diagnose(cancellationToken);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
