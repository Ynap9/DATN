using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Submission.Dtos.Approval;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Submission;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Submission
{
    // Phê duyệt thu nộp: API cần ThuNop.Approve; xem / tải lên văn bản đã ký mở thêm cho cơ quan nộp (service kiểm đúng đăng ký của mình)
    [Route("api/v{version:apiVersion}/submission/approval")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SubmissionApprovalController : BaseController
    {
        private readonly ISubmissionApprovalService _approvalService;

        public SubmissionApprovalController(ILogger<SubmissionApprovalController> logger, ISubmissionApprovalService approvalService) : base(logger)
        {
            _approvalService = approvalService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_APPROVE)]
        public ApiResponse FindApprovalPaging([FromQuery] FindPagingApprovalDto dto)
        {
            try
            {
                return new(_approvalService.FindApprovalPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/approve")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_APPROVE)]
        public async Task<ApiResponse> Approve([FromRoute] int id, [FromBody] ApproveSubmissionDto dto)
        {
            try
            {
                await _approvalService.Approve(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/send-back")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_APPROVE)]
        public async Task<ApiResponse> SendBack([FromRoute] int id, [FromBody] SendBackSubmissionDto dto)
        {
            try
            {
                await _approvalService.SendBack(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/minutes")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_APPROVE, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse FindMinutes([FromRoute] int id)
        {
            try
            {
                return new(_approvalService.FindMinutes(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("minutes/{minutesId}/input")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_APPROVE)]
        public ApiResponse SaveMinutesInput([FromRoute] int minutesId, [FromBody] SaveMinutesInputDto dto)
        {
            try
            {
                return new(_approvalService.SaveMinutesInput(minutesId, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // kind trống: sinh mọi văn bản chưa ký
        [HttpPost("{id}/minutes/generate")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_APPROVE)]
        public async Task<ApiResponse> GenerateMinutes([FromRoute] int id, [FromQuery] int? kind)
        {
            try
            {
                return new(await _approvalService.GenerateMinutes(id, kind));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // version: 1 bản sinh, 2 bản lưu trữ đã ký, 3 bản hai bên đã ký; cơ quan nộp chỉ xem văn bản đã ký của đăng ký của mình
        [HttpGet("minutes/{minutesId}/file")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_APPROVE, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        public ApiResponse FindMinutesFileUrl([FromRoute] int minutesId, [FromQuery] int version = SubmissionApprovalConst.FILE_VERSION_GENERATED)
        {
            try
            {
                return new(_approvalService.FindMinutesFileUrl(minutesId, version));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("minutes/signing-batch")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_APPROVE)]
        public async Task<ApiResponse> CreateSigningBatch([FromBody] CreateMinutesSigningBatchDto dto)
        {
            try
            {
                return new(await _approvalService.CreateSigningBatch(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/agency-minutes")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_APPROVE, PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        public ApiResponse FindAgencyMinutes([FromRoute] int id)
        {
            try
            {
                return new(_approvalService.FindAgencyMinutes(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("minutes/{minutesId}/agency-signed")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_APPROVE, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        [RequestSizeLimit(ArchiveConst.MAX_UPLOAD_BYTES)]
        [RequestFormLimits(MultipartBodyLengthLimit = ArchiveConst.MAX_UPLOAD_BYTES)]
        public async Task<ApiResponse> UploadAgencySigned([FromRoute] int minutesId, IFormFile file, CancellationToken cancellationToken)
        {
            try
            {
                await _approvalService.UploadAgencySigned(minutesId, file, cancellationToken);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    
        // ZIP hồ sơ không đạt (TT05 Đ25.4b): trạng thái + link tải khi sẵn sàng
        [HttpGet("{id}/return-zip")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_APPROVE, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        public ApiResponse FindReturnZip([FromRoute] int id)
        {
            try
            {
                return new(_approvalService.FindReturnZip(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/return-zip")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_APPROVE, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, PermissionConstants.FUNCTION_REGISTRATION_SUBMIT)]
        public ApiResponse RequestReturnZip([FromRoute] int id)
        {
            try
            {
                return new(_approvalService.RequestReturnZip(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
