using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.SearchIndex;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Core
{
    [Route("api/v{version:apiVersion}/core/search-index")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SearchIndexController : BaseController
    {
        private readonly ISearchIndexService _searchIndexService;

        public SearchIndexController(ILogger<SearchIndexController> logger, ISearchIndexService searchIndexService) : base(logger)
        {
            _searchIndexService = searchIndexService;
        }

        [HttpGet("status")]
        [Permission(PermissionConstants.FUNCTION_SEARCH_INDEX_MANAGE)]
        public ApiResponse FindStatus()
        {
            try
            {
                return new(_searchIndexService.FindStatus());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("error/paging")]
        [Permission(PermissionConstants.FUNCTION_SEARCH_INDEX_MANAGE)]
        public ApiResponse FindErrorPaging([FromQuery] FindPagingSearchIndexErrorDto dto)
        {
            try
            {
                return new(_searchIndexService.FindErrorPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("page/paging")]
        [Permission(PermissionConstants.FUNCTION_SEARCH_INDEX_MANAGE)]
        public ApiResponse FindPagePaging([FromQuery] FindPagingSearchIndexPageDto dto)
        {
            try
            {
                return new(_searchIndexService.FindPagePaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("rebuild")]
        [Permission(PermissionConstants.FUNCTION_SEARCH_INDEX_MANAGE)]
        public ApiResponse StartRebuild([FromBody] StartSearchRebuildDto dto)
        {
            try
            {
                return new(_searchIndexService.StartRebuild(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("error/{dossierId:int}/retry")]
        [Permission(PermissionConstants.FUNCTION_SEARCH_INDEX_MANAGE)]
        public ApiResponse Retry([FromRoute] int dossierId)
        {
            try
            {
                _searchIndexService.Retry(dossierId);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
