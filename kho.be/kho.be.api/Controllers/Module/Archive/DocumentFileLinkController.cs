using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.FileLink;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    [Route("api/v{version:apiVersion}/archive/file-link")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class DocumentFileLinkController : BaseController
    {
        private readonly IDocumentFileLinkService _documentFileLinkService;

        public DocumentFileLinkController(ILogger<DocumentFileLinkController> logger, IDocumentFileLinkService documentFileLinkService) : base(logger)
        {
            _documentFileLinkService = documentFileLinkService;
        }

        [HttpGet("dossier/{dossierId}")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindSharedFlags([FromRoute] int dossierId)
        {
            try
            {
                return new(_documentFileLinkService.FindSharedFlags(dossierId));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("document/{documentId}")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindShared([FromRoute] int documentId)
        {
            try
            {
                return new(_documentFileLinkService.FindShared(documentId));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("document/{documentId}")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_UPDATE)]
        public ApiResponse SetOriginal([FromRoute] int documentId, [FromBody] SetOriginalDocumentDto dto)
        {
            try
            {
                _documentFileLinkService.SetOriginal(documentId, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
