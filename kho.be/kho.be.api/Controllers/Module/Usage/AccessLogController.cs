using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Usage.Dtos.AccessLog;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Usage
{
    // Nhật ký truy cập chỉ đọc: không có API sửa / xoá
    [Route("api/v{version:apiVersion}/usage/access-log")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class AccessLogController : BaseController
    {
        private readonly IAccessLogService _accessLogService;

        public AccessLogController(ILogger<AccessLogController> logger, IAccessLogService accessLogService) : base(logger)
        {
            _accessLogService = accessLogService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_ACCESS_LOG_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingAccessLogDto dto)
        {
            try
            {
                return new(_accessLogService.FindPaging(dto));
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
                return new(_accessLogService.FindUsers());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("export")]
        [Permission(PermissionConstants.FUNCTION_ACCESS_LOG_VIEW)]
        public IActionResult Export([FromQuery] FindPagingAccessLogDto dto)
        {
            try
            {
                var file = _accessLogService.Export(dto);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
