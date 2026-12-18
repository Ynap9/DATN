using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.ArchiveImport;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    [Route("api/v{version:apiVersion}/archive/import")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ArchiveImportController : BaseController
    {
        private readonly IArchiveImportService _archiveImportService;

        public ArchiveImportController(ILogger<ArchiveImportController> logger, IArchiveImportService archiveImportService) : base(logger)
        {
            _archiveImportService = archiveImportService;
        }

        [HttpPost]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_IMPORT)]
        [RequestSizeLimit(ArchiveConst.MAX_UPLOAD_BYTES)]
        [RequestFormLimits(MultipartBodyLengthLimit = ArchiveConst.MAX_UPLOAD_BYTES)]
        public async Task<ApiResponse> Create([FromForm] CreateArchiveImportDto dto)
        {
            try
            {
                return new(await _archiveImportService.Create(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{accessionId}")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_IMPORT, PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindById([FromRoute] int accessionId)
        {
            try
            {
                return new(_archiveImportService.FindById(accessionId));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("by-fonds/{fondsId}")]
        [Permission(PermissionConstants.FUNCTION_FONDS_VIEW, PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindByFonds([FromRoute] int fondsId)
        {
            try
            {
                return new(_archiveImportService.FindByFonds(fondsId));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("{accessionId}")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_IMPORT)]
        public async Task<ApiResponse> Delete([FromRoute] int accessionId)
        {
            try
            {
                await _archiveImportService.Delete(accessionId);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
