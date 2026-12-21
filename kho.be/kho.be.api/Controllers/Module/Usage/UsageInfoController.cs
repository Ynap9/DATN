using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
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
    // Phiếu cung cấp thông tin; danh sách, chi tiết, lịch sử, ý kiến QLNN dùng chung api/v1/usage/request
    [Route("api/v{version:apiVersion}/usage/info")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class UsageInfoController : BaseController
    {
        private readonly IUsageInfoService _usageInfoService;

        public UsageInfoController(ILogger<UsageInfoController> logger, IUsageInfoService usageInfoService) : base(logger)
        {
            _usageInfoService = usageInfoService;
        }

        [HttpGet("catalog-field")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE)]
        public ApiResponse FindCatalogFieldOptions()
        {
            try
            {
                return new(_usageInfoService.FindCatalogFieldOptions());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE)]
        public async Task<ApiResponse> Create([FromBody] CreateUsageInfoRequestDto dto)
        {
            try
            {
                return new(await _usageInfoService.Create(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/review")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW)]
        public async Task<ApiResponse> Review([FromRoute] int id, [FromBody] ReviewUsageInfoRequestDto dto)
        {
            try
            {
                return new(await _usageInfoService.Review(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/result")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW)]
        [RequestSizeLimit(UsageRequestConst.RESULT_REQUEST_MAX_BYTES)]
        [RequestFormLimits(MultipartBodyLengthLimit = UsageRequestConst.RESULT_REQUEST_MAX_BYTES)]
        public async Task<ApiResponse> UploadResult([FromRoute] int id, [FromForm] UploadUsageInfoResultDto dto)
        {
            try
            {
                await _usageInfoService.UploadResult(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/result-url")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW, PermissionConstants.FUNCTION_INFO_APPROVE)]
        public ApiResponse FindResultFileUrl([FromRoute] int id, [FromQuery] string? objectKey)
        {
            try
            {
                return new(_usageInfoService.FindResultFileUrl(id, objectKey));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/submit-result")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW)]
        public async Task<ApiResponse> SubmitResult([FromRoute] int id)
        {
            try
            {
                await _usageInfoService.SubmitResult(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/approve-result")]
        [Permission(PermissionConstants.FUNCTION_INFO_APPROVE)]
        public async Task<ApiResponse> ApproveResult([FromRoute] int id, [FromBody] ApproveUsageInfoResultDto dto)
        {
            try
            {
                return new(await _usageInfoService.ApproveResult(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/return-result")]
        [Permission(PermissionConstants.FUNCTION_INFO_APPROVE)]
        public async Task<ApiResponse> ReturnResult([FromRoute] int id, [FromBody] ReturnUsageInfoResultDto dto)
        {
            try
            {
                await _usageInfoService.ReturnResult(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/signing-batch")]
        [Permission(PermissionConstants.FUNCTION_INFO_APPROVE)]
        public async Task<ApiResponse> CreateSigningBatch([FromRoute] int id, [FromBody] CreateUsageInfoSigningBatchDto dto)
        {
            try
            {
                return new(await _usageInfoService.CreateSigningBatch(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/deliver-paper")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW)]
        public async Task<ApiResponse> DeliverPaper([FromRoute] int id)
        {
            try
            {
                await _usageInfoService.DeliverPaper(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
