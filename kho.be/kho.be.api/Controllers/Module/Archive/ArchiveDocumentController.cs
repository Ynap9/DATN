using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    [Route("api/v{version:apiVersion}/archive/document")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ArchiveDocumentController : BaseController
    {
        private readonly IArchiveDocumentService _archiveDocumentService;

        public ArchiveDocumentController(ILogger<ArchiveDocumentController> logger, IArchiveDocumentService archiveDocumentService) : base(logger)
        {
            _archiveDocumentService = archiveDocumentService;
        }

        [HttpPost("search")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse Search([FromBody] SearchArchiveDocumentDto dto)
        {
            try
            {
                return new(_archiveDocumentService.Search(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("filter-fields")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindFilterFields([FromQuery] FindArchiveFilterFieldDto dto)
        {
            try
            {
                return new(_archiveDocumentService.FindFilterFields(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("document-types")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindDocumentTypes()
        {
            try
            {
                return new(_archiveDocumentService.FindDocumentTypes());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
