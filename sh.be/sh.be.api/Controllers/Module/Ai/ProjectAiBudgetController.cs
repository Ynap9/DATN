using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sh.be.api.Attributes;
using sh.be.api.Base;
using sh.be.applications.Module.Ai.Dtos.ProjectAiBudget;
using sh.be.applications.Module.Ai.Interfaces.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Versioning;
using sh.be.shared.HttpRequest;

namespace sh.be.api.Controllers.Module.Ai
{
    [Route("api/v{version:apiVersion}/ai/project-budget")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ProjectAiBudgetController : BaseController
    {
        private readonly IProjectAiBudgetService _projectAiBudgetService;
        public ProjectAiBudgetController(ILogger<ProjectAiBudgetController> logger, IProjectAiBudgetService projectAiBudgetService) : base(logger)
        {
            _projectAiBudgetService = projectAiBudgetService;
        }

        [HttpGet("{projectId:int}")]
        [Permission(PermissionConstants.FUNCTION_AI_PROJECT_CONFIG_VIEW)]
        public async Task<ApiResponse> FindByProject([FromRoute] int projectId)
        {
            try
            {
                var data = await _projectAiBudgetService.FindByProject(projectId);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{projectId:int}")]
        [Permission(PermissionConstants.FUNCTION_AI_PROJECT_CONFIG_UPDATE)]
        public async Task<ApiResponse> Save([FromRoute] int projectId, [FromBody] SaveProjectAiBudgetDto dto)
        {
            try
            {
                await _projectAiBudgetService.Save(projectId, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
