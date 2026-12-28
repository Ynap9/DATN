using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.FullTextSearch;
using kho.be.applications.Module.Usage.Dtos.ArchiveSearch;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Search;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace kho.be.api.Controllers.Module.Usage
{
    [Route("api/v{version:apiVersion}/usage/search")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ArchiveSearchController : BaseController
    {
        private readonly IArchiveSearchService _archiveSearchService;

        public ArchiveSearchController(ILogger<ArchiveSearchController> logger, IArchiveSearchService archiveSearchService) : base(logger)
        {
            _archiveSearchService = archiveSearchService;
        }

        [HttpGet]
        [Permission(PermissionConstants.FUNCTION_SEARCH)]
        public ApiResponse SearchDossiers([FromQuery] FindPagingPublicDossierDto dto)
        {
            try
            {
                return new(_archiveSearchService.SearchDossiers(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("full-text")]
        [Permission(PermissionConstants.FUNCTION_SEARCH)]
        [EnableRateLimiting(SearchKeywordConst.SEARCH_RATE_LIMIT_POLICY)]
        public ApiResponse SearchFullText([FromQuery] FindPagingFullTextDto dto)
        {
            try
            {
                return new(_archiveSearchService.SearchFullText(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("suggest")]
        [Permission(PermissionConstants.FUNCTION_SEARCH)]
        [EnableRateLimiting(SearchKeywordConst.SUGGEST_RATE_LIMIT_POLICY)]
        public ApiResponse Suggest([FromQuery] string? keyword)
        {
            try
            {
                return new(_archiveSearchService.Suggest(keyword));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_SEARCH)]
        public ApiResponse FindPublicDossier([FromRoute] int id)
        {
            try
            {
                return new(_archiveSearchService.FindPublicDossier(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/documents")]
        [Permission(PermissionConstants.FUNCTION_SEARCH)]
        public ApiResponse FindPublicDocuments([FromRoute] int id)
        {
            try
            {
                return new(_archiveSearchService.FindPublicDocuments(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // Trả luồng PDF bản đọc để xem trong trang; lỗi thì trả ApiResponse như các API khác
        [HttpGet("document/{documentId:int}/reading-copy")]
        [Permission(PermissionConstants.FUNCTION_SEARCH)]
        public async Task<IActionResult> FindPublicReadingCopy([FromRoute] int documentId)
        {
            try
            {
                var readingCopy = await _archiveSearchService.FindPublicReadingCopy(documentId);
                Response.Headers.ContentDisposition = String.Format(ArchiveSearchConst.INLINE_DISPOSITION_FORMAT, readingCopy.FileName);
                return File(readingCopy.Content, ArchiveConst.PDF_MIME_TYPE);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }

        [HttpGet("topics")]
        [Permission(PermissionConstants.FUNCTION_SEARCH)]
        public ApiResponse FindPublicTopics()
        {
            try
            {
                return new(_archiveSearchService.FindPublicTopics());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("fonds")]
        [Permission(PermissionConstants.FUNCTION_SEARCH)]
        public ApiResponse FindPublicFonds()
        {
            try
            {
                return new(_archiveSearchService.FindPublicFonds());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("document-types")]
        [Permission(PermissionConstants.FUNCTION_SEARCH)]
        public ApiResponse FindPublicDocumentTypes()
        {
            try
            {
                return new(_archiveSearchService.FindPublicDocumentTypes());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
