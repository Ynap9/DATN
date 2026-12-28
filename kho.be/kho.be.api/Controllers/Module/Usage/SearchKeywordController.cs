using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Usage.Dtos.SearchKeyword;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Usage
{
    // Từ khoá đã tìm chỉ đọc: không có API sửa / xoá; ai xem được nhật ký truy cập thì xem được
    [Route("api/v{version:apiVersion}/usage/search-keyword")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SearchKeywordController : BaseController
    {
        private readonly ISearchKeywordService _searchKeywordService;

        public SearchKeywordController(ILogger<SearchKeywordController> logger, ISearchKeywordService searchKeywordService) : base(logger)
        {
            _searchKeywordService = searchKeywordService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_ACCESS_LOG_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingSearchKeywordDto dto)
        {
            try
            {
                return new(_searchKeywordService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("users")]
        [Permission(PermissionConstants.FUNCTION_ACCESS_LOG_VIEW)]
        public ApiResponse FindUsers()
        {
            try
            {
                return new(_searchKeywordService.FindUsers());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("export")]
        [Permission(PermissionConstants.FUNCTION_ACCESS_LOG_VIEW)]
        public IActionResult Export([FromQuery] FindPagingSearchKeywordDto dto)
        {
            try
            {
                var file = _searchKeywordService.Export(dto);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
