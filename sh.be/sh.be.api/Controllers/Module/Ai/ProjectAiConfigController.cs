using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sh.be.api.Attributes;
using sh.be.api.Base;
using sh.be.applications.Module.Ai.Dtos.ProjectAiConfig;
using sh.be.applications.Module.Ai.Interfaces.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Versioning;
using sh.be.shared.HttpRequest;

namespace sh.be.api.Controllers.Module.Ai
{
    [Route("api/v{version:apiVersion}/ai/project-config")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ProjectAiConfigController : BaseController
    {
        private readonly IProjectAiConfigService _projectAiConfigService;
        public ProjectAiConfigController(ILogger<ProjectAiConfigController> logger, IProjectAiConfigService projectAiConfigService) : base(logger)
        {
            _projectAiConfigService = projectAiConfigService;
        }

        [HttpGet("project/{projectId:int}/document-type/{documentTypeId:int}")]
        [Permission(PermissionConstants.FUNCTION_AI_PROJECT_CONFIG_VIEW)]
        public async Task<ApiResponse> FindByPair([FromRoute] int projectId, [FromRoute] int documentTypeId)
        {
            try
            {
                var data = await _projectAiConfigService.FindByPair(projectId, documentTypeId);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("project/{projectId:int}/document-type/{documentTypeId:int}")]
        [Permission(PermissionConstants.FUNCTION_AI_PROJECT_CONFIG_UPDATE)]
        public async Task<ApiResponse> Save([FromRoute] int projectId, [FromRoute] int documentTypeId, [FromBody] SaveProjectAiConfigDto dto)
        {
            try
            {
                var data = await _projectAiConfigService.Save(projectId, documentTypeId, dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("project/{projectId:int}/document-type/{documentTypeId:int}")]
        [Permission(PermissionConstants.FUNCTION_AI_PROJECT_CONFIG_UPDATE)]
        public async Task<ApiResponse> Delete([FromRoute] int projectId, [FromRoute] int documentTypeId)
        {
            try
            {
                await _projectAiConfigService.Delete(projectId, documentTypeId);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
