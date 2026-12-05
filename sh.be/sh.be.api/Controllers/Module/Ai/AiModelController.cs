using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sh.be.api.Attributes;
using sh.be.api.Base;
using sh.be.applications.Module.Ai.Dtos.AiModel;
using sh.be.applications.Module.Ai.Interfaces.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Versioning;
using sh.be.shared.HttpRequest;

namespace sh.be.api.Controllers.Module.Ai
{
    [Route("api/v{version:apiVersion}/ai/model")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class AiModelController : BaseController
    {
        private readonly IAiModelService _aiModelService;
        public AiModelController(ILogger<AiModelController> logger, IAiModelService aiModelService) : base(logger)
        {
            _aiModelService = aiModelService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_AI_PROVIDER_VIEW)]
        public async Task<ApiResponse> FindPaging([FromQuery] FindPagingAiModelDto dto)
        {
            try
            {
                var data = await _aiModelService.FindPaging(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_AI_PROVIDER_VIEW)]
        public async Task<ApiResponse> FindById([FromRoute] int id)
        {
            try
            {
                var data = await _aiModelService.FindById(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("")]
        [Permission(PermissionConstants.FUNCTION_AI_PROVIDER_UPDATE)]
        public async Task<ApiResponse> Create([FromBody] CreateAiModelDto dto)
        {
            try
            {
                var data = await _aiModelService.Create(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_AI_PROVIDER_UPDATE)]
        public async Task<ApiResponse> Update([FromRoute] int id, [FromBody] UpdateAiModelDto dto)
        {
            try
            {
                await _aiModelService.Update(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_AI_PROVIDER_UPDATE)]
        public async Task<ApiResponse> Delete([FromRoute] int id)
        {
            try
            {
                await _aiModelService.Delete(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
