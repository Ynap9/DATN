using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Usage.Dtos.Reader;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace kho.be.api.Controllers.Module.Usage
{
    [Route("api/v{version:apiVersion}/usage/reader")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ReaderController : BaseController
    {
        private readonly IReaderService _readerService;

        public ReaderController(ILogger<ReaderController> logger, IReaderService readerService) : base(logger)
        {
            _readerService = readerService;
        }

        // Trang đăng ký công khai, chưa có tài khoản nên không đăng nhập
        [HttpPost("register")]
        [AllowAnonymous]
        [EnableRateLimiting(ReaderConst.REGISTER_RATE_LIMIT_POLICY)]
        [RequestSizeLimit(ReaderConst.REGISTER_REQUEST_MAX_BYTES)]
        [RequestFormLimits(MultipartBodyLengthLimit = ReaderConst.REGISTER_REQUEST_MAX_BYTES)]
        public async Task<ApiResponse> Register([FromForm] RegisterReaderDto dto)
        {
            try
            {
                return new(await _readerService.Register(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet]
        [Permission(PermissionConstants.FUNCTION_READER_VIEW, PermissionConstants.FUNCTION_READER_APPROVE)]
        public ApiResponse FindPaging([FromQuery] FindPagingReaderDto dto)
        {
            try
            {
                return new(_readerService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_READER_VIEW, PermissionConstants.FUNCTION_READER_APPROVE)]
        public ApiResponse FindById([FromRoute] int id)
        {
            try
            {
                return new(_readerService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/attachment-url")]
        [Permission(PermissionConstants.FUNCTION_READER_VIEW, PermissionConstants.FUNCTION_READER_APPROVE)]
        public ApiResponse FindAttachmentUrl([FromRoute] int id)
        {
            try
            {
                return new(_readerService.FindAttachmentUrl(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/approve")]
        [Permission(PermissionConstants.FUNCTION_READER_APPROVE)]
        public async Task<ApiResponse> Approve([FromRoute] int id, [FromBody] ApproveReaderDto dto)
        {
            try
            {
                await _readerService.Approve(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/reject")]
        [Permission(PermissionConstants.FUNCTION_READER_APPROVE)]
        public async Task<ApiResponse> Reject([FromRoute] int id, [FromBody] RejectReaderDto dto)
        {
            try
            {
                await _readerService.Reject(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_READER_APPROVE)]
        public ApiResponse Update([FromRoute] int id, [FromBody] UpdateReaderDto dto)
        {
            try
            {
                _readerService.Update(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
