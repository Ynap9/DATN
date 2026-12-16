using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.DigitalSignature.Dtos.Tool;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;

namespace kho.be.api.Controllers.Module.DigitalSignature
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
