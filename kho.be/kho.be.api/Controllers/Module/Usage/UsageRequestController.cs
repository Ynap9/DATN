using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Usage.Dtos.UsageRequest;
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
    [Route("api/v{version:apiVersion}/usage/request")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class UsageRequestController : BaseController
    {
        private readonly IUsageRequestService _usageRequestService;

        public UsageRequestController(ILogger<UsageRequestController> logger, IUsageRequestService usageRequestService) : base(logger)
        {
            _usageRequestService = usageRequestService;
        }

        [HttpPost]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE)]
        [RequestSizeLimit(UsageRequestConst.CREATE_REQUEST_MAX_BYTES)]
        [RequestFormLimits(MultipartBodyLengthLimit = UsageRequestConst.CREATE_REQUEST_MAX_BYTES)]
        public async Task<ApiResponse> Create([FromForm] CreateUsageRequestDto dto)
        {
            try
            {
                return new(await _usageRequestService.Create(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/cancel")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE)]
        public ApiResponse Cancel([FromRoute] int id)
        {
            try
            {
                _usageRequestService.Cancel(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("my")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE)]
        public ApiResponse FindMyPaging([FromQuery] FindPagingMyUsageRequestDto dto)
        {
            try
            {
                return new(_usageRequestService.FindMyPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW, PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE, PermissionConstants.FUNCTION_INFO_APPROVE)]
        public ApiResponse FindPaging([FromQuery] FindPagingUsageRequestDto dto)
        {
            try
            {
                return new(_usageRequestService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("state")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE)]
        public ApiResponse FindStatePaging([FromQuery] FindPagingStateUsageRequestDto dto)
        {
            try
            {
                return new(_usageRequestService.FindStatePaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // Service lọc tiếp: độc giả chỉ phiếu của mình, QLNN chỉ phiếu có dòng được trình
        [HttpGet("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE, PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW,
            PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE, PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE, PermissionConstants.FUNCTION_INFO_APPROVE)]
        public ApiResponse FindById([FromRoute] int id)
        {
            try
            {
                return new(_usageRequestService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/evidence-url")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_CREATE, PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW,
            PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE, PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE)]
        public ApiResponse FindEvidenceUrl([FromRoute] int id)
        {
            try
            {
                return new(_usageRequestService.FindEvidenceUrl(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/review")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW)]
        public async Task<ApiResponse> ReviewItems([FromRoute] int id, [FromBody] ReviewUsageRequestItemsDto dto)
        {
            try
            {
                await _usageRequestService.ReviewItems(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/submit-state")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW)]
        public async Task<ApiResponse> SubmitToState([FromRoute] int id)
        {
            try
            {
                await _usageRequestService.SubmitToState(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/state-review")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE)]
        public async Task<ApiResponse> StateReview([FromRoute] int id, [FromBody] StateReviewUsageRequestDto dto)
        {
            try
            {
                await _usageRequestService.StateReview(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/submit-batch")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW)]
        public async Task<ApiResponse> SubmitBatch([FromRoute] int id)
        {
            try
            {
                await _usageRequestService.SubmitBatch(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/approve-batch")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE)]
        public async Task<ApiResponse> ApproveBatch([FromRoute] int id, [FromBody] ApproveUsageRequestBatchDto dto)
        {
            try
            {
                await _usageRequestService.ApproveBatch(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/return-batch")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE)]
        public async Task<ApiResponse> ReturnBatch([FromRoute] int id, [FromBody] ReturnUsageRequestBatchDto dto)
        {
            try
            {
                await _usageRequestService.ReturnBatch(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/confirm-paid")]
        [Permission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW)]
        public ApiResponse ConfirmPaid([FromRoute] int id)
        {
            try
            {
                _usageRequestService.ConfirmPaid(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
