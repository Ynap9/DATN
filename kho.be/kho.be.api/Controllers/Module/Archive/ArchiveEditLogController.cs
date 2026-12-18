using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.ArchiveEdit;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    [Route("api/v{version:apiVersion}/archive/edit-log")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ArchiveEditLogController : BaseController
    {
        private readonly IArchiveEditService _archiveEditService;

        public ArchiveEditLogController(ILogger<ArchiveEditLogController> logger, IArchiveEditService archiveEditService) : base(logger)
        {
            _archiveEditService = archiveEditService;
        }

        [HttpGet("{id}/restore-preview")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse PreviewRestore([FromRoute] int id)
        {
            try
            {
                return new(_archiveEditService.PreviewRestore(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/restore")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_UPDATE)]
        public ApiResponse Restore([FromRoute] int id, [FromBody] RestoreArchiveEditLogDto dto)
        {
            try
            {
                _archiveEditService.Restore(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
