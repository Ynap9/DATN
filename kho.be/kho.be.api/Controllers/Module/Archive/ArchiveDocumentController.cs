using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Dtos.ArchiveEdit;
using kho.be.applications.Module.Archive.Dtos.FullTextSearch;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Search;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace kho.be.api.Controllers.Module.Archive
{
    [Route("api/v{version:apiVersion}/archive/document")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ArchiveDocumentController : BaseController
    {
        private readonly IArchiveDocumentService _archiveDocumentService;
        private readonly IArchiveEditService _archiveEditService;

        public ArchiveDocumentController(ILogger<ArchiveDocumentController> logger, IArchiveDocumentService archiveDocumentService,
            IArchiveEditService archiveEditService) : base(logger)
        {
            _archiveDocumentService = archiveDocumentService;
            _archiveEditService = archiveEditService;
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

        [HttpGet("full-text")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        [EnableRateLimiting(SearchKeywordConst.SEARCH_RATE_LIMIT_POLICY)]
        public ApiResponse SearchFullText([FromQuery] FindPagingArchiveFullTextDto dto)
        {
            try
            {
                return new(_archiveDocumentService.SearchFullText(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("suggest")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        [EnableRateLimiting(SearchKeywordConst.SUGGEST_RATE_LIMIT_POLICY)]
        public ApiResponse Suggest([FromQuery] string? keyword)
        {
            try
            {
                return new(_archiveDocumentService.Suggest(keyword));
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

        [HttpPut("{id}")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_UPDATE)]
        public ApiResponse Update([FromRoute] int id, [FromBody] UpdateArchiveDocumentDto dto)
        {
            try
            {
                dto.Id = id;
                _archiveEditService.UpdateDocument(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/edit-logs")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindEditLogs([FromRoute] int id)
        {
            try
            {
                return new(_archiveEditService.FindDocumentEditLogs(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/edit")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindForEdit([FromRoute] int id)
        {
            try
            {
                return new(_archiveEditService.FindDocumentForEdit(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
