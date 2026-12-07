using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sh.be.api.Attributes;
using sh.be.api.Base;
using sh.be.applications.Module.Ai.Dtos.AiOcr;
using sh.be.applications.Module.Ai.Interfaces.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Versioning;
using sh.be.shared.HttpRequest;

namespace sh.be.api.Controllers.Module.Ai
{
    [Route("api/v{version:apiVersion}/ai/ocr")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class AiOcrController : BaseController
    {
        private readonly IAiOcrService _aiOcrService;
        public AiOcrController(ILogger<AiOcrController> logger, IAiOcrService aiOcrService) : base(logger)
        {
            _aiOcrService = aiOcrService;
        }

        [HttpPost("submission/{submissionId:int}/preview")]
        [Permission(PermissionConstants.FUNCTION_AI_OCR_PREVIEW)]
        public async Task<ApiResponse> Preview([FromRoute] int submissionId, CancellationToken cancellationToken)
        {
            try
            {
                var data = await _aiOcrService.ExtractSubmission(submissionId, cancellationToken);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("project/{projectId:int}/run")]
        [Permission(PermissionConstants.FUNCTION_AI_OCR_RUN)]
        public async Task<ApiResponse> RunProject([FromRoute] int projectId, [FromBody] RunProjectAiOcrDto dto)
        {
            try
            {
                var data = await _aiOcrService.RunProject(projectId, dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
