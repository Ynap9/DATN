using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Usage.Dtos.UsageCopy;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Usage
{
    [Route("api/v{version:apiVersion}/usage/copy")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class UsageCopyController : BaseController
    {
        private readonly IUsageCopyService _usageCopyService;

        public UsageCopyController(ILogger<UsageCopyController> logger, IUsageCopyService usageCopyService) : base(logger)
        {
            _usageCopyService = usageCopyService;
        }

        // Bản đọc theo phiếu: luồng PDF xem trong trang; lỗi thì trả ApiResponse như các API khác
        [HttpGet("read/{documentId:int}")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE)]
        public async Task<IActionResult> OpenReadingCopy([FromRoute] int documentId)
        {
            try
            {
                var file = await _usageCopyService.OpenReadingCopy(documentId);
                Response.Headers.ContentDisposition = String.Format(ArchiveSearchConst.INLINE_DISPOSITION_FORMAT, file.FileName);
                return File(file.Content, file.ContentType);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }

        // Service lọc tiếp: độc giả chỉ phiếu của mình
        [HttpGet("request/{requestId:int}")]
        [Permission(PermissionConstants.FUNCTION_COPY_ISSUE, PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW, PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE,
            PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE, PermissionConstants.FUNCTION_INFO_APPROVE)]
        public ApiResponse FindByRequest([FromRoute] int requestId)
        {
            try
            {
                return new(_usageCopyService.FindByRequest(requestId));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("issue")]
        [Permission(PermissionConstants.FUNCTION_COPY_ISSUE)]
        public ApiResponse IssueCopies([FromBody] IssueUsageCopyDto dto)
        {
            try
            {
                return new(_usageCopyService.IssueCopies(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("dip")]
        [Permission(PermissionConstants.FUNCTION_COPY_ISSUE)]
        public ApiResponse BuildDip([FromBody] IssueUsageCopyDto dto)
        {
            try
            {
                return new(_usageCopyService.BuildDip(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("reissue")]
        [Permission(PermissionConstants.FUNCTION_COPY_ISSUE)]
        public ApiResponse ReissueCopies([FromBody] ReissueUsageCopyDto dto)
        {
            try
            {
                return new(_usageCopyService.ReissueCopies(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("dip/package")]
        [Permission(PermissionConstants.FUNCTION_COPY_ISSUE)]
        public ApiResponse PackageDip([FromBody] PackageUsageDipDto dto)
        {
            try
            {
                return new(_usageCopyService.PackageDip(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("signing-batch")]
        [Permission(PermissionConstants.FUNCTION_COPY_ISSUE)]
        public async Task<ApiResponse> CreateSigningBatch([FromBody] CreateUsageCopySigningBatchDto dto)
        {
            try
            {
                return new(await _usageCopyService.CreateSigningBatch(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("paper")]
        [Permission(PermissionConstants.FUNCTION_COPY_ISSUE)]
        public ApiResponse MarkPaperIssued([FromBody] MarkPaperIssuedDto dto)
        {
            try
            {
                _usageCopyService.MarkPaperIssued(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/download")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE)]
        public async Task<IActionResult> Download([FromRoute] int id)
        {
            try
            {
                var file = await _usageCopyService.Download(id);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
