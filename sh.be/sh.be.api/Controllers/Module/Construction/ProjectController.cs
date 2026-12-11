using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sh.be.api.Attributes;
using sh.be.api.Base;
using sh.be.applications.Module.Construction.Dtos.Project;
using sh.be.applications.Module.Construction.Dtos.ProjectDeadline;
using sh.be.applications.Module.Construction.Interfaces.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Versioning;
using sh.be.shared.HttpRequest;

namespace sh.be.api.Controllers.Module.Construction
{
    [Route("api/v{version:apiVersion}/construction/project")]
    [ApiController]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ProjectController : BaseController
    {
        private readonly IProjectService _projectService;
        private readonly IProjectDeadlineService _projectDeadlineService;
        private readonly IProjectStorageReleaseService _projectStorageReleaseService;
        public ProjectController(ILogger<ProjectController> logger, IProjectService projectService, IProjectDeadlineService projectDeadlineService,
            IProjectStorageReleaseService projectStorageReleaseService) : base(logger)
        {
            _projectService = projectService;
            _projectDeadlineService = projectDeadlineService;
            _projectStorageReleaseService = projectStorageReleaseService;
        }

        [HttpGet("")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_VIEW)]
        public async Task<ApiResponse> GetList()
        {
            try
            {
                var data = await _projectService.GetList();
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("dropdown")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_VIEW)]
        public async Task<ApiResponse> GetProjectDropDown()
        {
            try
            {
                var data = await _projectService.GetProjectDropDown();
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_VIEW)]
        public async Task<ApiResponse> FindPaging([FromQuery] FindPagingProjectDto dto)
        {
            try
            {
                var data = await _projectService.FindPaging(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("deadline")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_DEADLINE)]
        public async Task<ApiResponse> FindDeadlinePaging([FromQuery] FindPagingProjectDeadlineDto dto)
        {
            try
            {
                var data = await _projectDeadlineService.FindPaging(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("deadline-check/run")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_DEADLINE)]
        public async Task<ApiResponse> RunDeadlineCheck()
        {
            try
            {
                var data = await _projectDeadlineService.Run();
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("deadline-check/status")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_DEADLINE)]
        public async Task<ApiResponse> FindDeadlineCheckStatus()
        {
            try
            {
                var data = await _projectDeadlineService.FindStatus();
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("deadline-notification/paging")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_DEADLINE)]
        public async Task<ApiResponse> FindDeadlineNotificationPaging([FromQuery] FindPagingProjectDeadlineNotificationDto dto)
        {
            try
            {
                var data = await _projectDeadlineService.FindNotificationPaging(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_VIEW)]
        public async Task<ApiResponse> FindById([FromRoute] int id)
        {
            try
            {
                var data = await _projectService.FindById(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/acceptance")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_VIEW)]
        public async Task<ApiResponse> FindAcceptance([FromRoute] int id)
        {
            try
            {
                var data = await _projectService.FindAcceptance(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/acceptance/report")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_VIEW)]
        public async Task<IActionResult> ExportAcceptanceReport([FromRoute] int id)
        {
            try
            {
                var file = await _projectService.ExportAcceptanceReport(id);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }

        [HttpPost("{id:int}/acceptance/start")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_ACCEPT)]
        public async Task<ApiResponse> StartAcceptance([FromRoute] int id, [FromBody] TransitionAcceptanceProjectDto dto)
        {
            try
            {
                var data = await _projectService.StartAcceptance(id, dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/acceptance/finish")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_ACCEPT)]
        public async Task<ApiResponse> FinishAcceptance([FromRoute] int id, [FromBody] TransitionAcceptanceProjectDto dto)
        {
            try
            {
                var data = await _projectService.FinishAcceptance(id, dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/acceptance/expire")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_ACCEPT)]
        public async Task<ApiResponse> ExpireAcceptance([FromRoute] int id, [FromBody] ExpireAcceptanceProjectDto dto)
        {
            try
            {
                var data = await _projectService.ExpireAcceptance(id, dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/acceptance/reopen")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_ACCEPT)]
        public async Task<ApiResponse> ReopenAcceptance([FromRoute] int id, [FromBody] ReopenAcceptanceProjectDto dto)
        {
            try
            {
                var data = await _projectService.ReopenAcceptance(id, dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_CREATE)]
        public async Task<ApiResponse> Create([FromBody] CreateProjectDto dto)
        {
            try
            {
                var data = await _projectService.Create(dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_UPDATE)]
        public async Task<ApiResponse> Update([FromRoute] int id, [FromBody] UpdateProjectDto dto)
        {
            try
            {
                await _projectService.Update(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/storage-release/preview")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_UPDATE)]
        public async Task<ApiResponse> PreviewStorageRelease([FromRoute] int id)
        {
            try
            {
                var data = await _projectStorageReleaseService.Preview(id);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/storage-release")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_UPDATE)]
        public async Task<ApiResponse> StartStorageRelease([FromRoute] int id, [FromBody] StartProjectStorageReleaseDto dto)
        {
            try
            {
                var data = await _projectStorageReleaseService.Start(id, dto);
                return new(data);
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("admin/delete/{id:int}")]
        [Permission(PermissionConstants.FUNCTION_PROJECT_DELETE)]
        public async Task<ApiResponse> DeleteCascade([FromRoute] int id)
        {
            try
            {
                await _projectService.DeleteCascade(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
