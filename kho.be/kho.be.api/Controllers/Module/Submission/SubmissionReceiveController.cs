using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;
using kho.be.applications.Module.Submission.Dtos.Receive;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Submission
{
    // Tiếp nhận và xử lý nghiệp vụ hồ sơ thu nộp: mọi API cần Receive; các API xem kết quả (trừ danh sách) cho cả Lãnh đạo phê duyệt
    [Route("api/v{version:apiVersion}/submission/receive")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SubmissionReceiveController : BaseController
    {
        private readonly ISubmissionReceiveService _receiveService;

        public SubmissionReceiveController(ILogger<SubmissionReceiveController> logger, ISubmissionReceiveService receiveService) : base(logger)
        {
            _receiveService = receiveService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse FindReceivePaging([FromQuery] FindPagingReceiveDto dto)
        {
            try
            {
                return new(_receiveService.FindReceivePaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/summary")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, PermissionConstants.FUNCTION_SUBMISSION_APPROVE)]
        public ApiResponse FindReceiveSummary([FromRoute] int id)
        {
            try
            {
                return new(_receiveService.FindReceiveSummary(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/receive")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public async Task<ApiResponse> ReceiveRegistration([FromRoute] int id)
        {
            try
            {
                await _receiveService.ReceiveRegistration(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/dossiers")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, PermissionConstants.FUNCTION_SUBMISSION_APPROVE)]
        public ApiResponse FindReceiveDossiers([FromRoute] int id, [FromQuery] FindPagingReceiveDossierDto dto)
        {
            try
            {
                return new(_receiveService.FindReceiveDossiers(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("dossier/{id}/documents")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, PermissionConstants.FUNCTION_SUBMISSION_APPROVE)]
        public ApiResponse FindReceiveDocuments([FromRoute] int id)
        {
            try
            {
                return new(_receiveService.FindReceiveDocuments(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("dossier/{id}/documents/review")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse ReviewDocuments([FromRoute] int id, [FromBody] ReviewDocumentsDto dto)
        {
            try
            {
                _receiveService.ReviewDocuments(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("dossier/{id}/review")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse ReviewDossier([FromRoute] int id, [FromBody] ReviewDossierDto dto)
        {
            try
            {
                _receiveService.ReviewDossier(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("dossier/{id}/duplicate-decision")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse DecideDuplicate([FromRoute] int id, [FromBody] DecideArchiveDuplicateDto dto)
        {
            try
            {
                _receiveService.DecideDuplicate(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/report")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, PermissionConstants.FUNCTION_SUBMISSION_APPROVE)]
        public ApiResponse FindProcessReport([FromRoute] int id)
        {
            try
            {
                return new(_receiveService.FindProcessReport(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}/report")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse SaveProcessReport([FromRoute] int id, [FromBody] SaveProcessReportDto dto)
        {
            try
            {
                _receiveService.SaveProcessReport(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/report/file")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, PermissionConstants.FUNCTION_SUBMISSION_APPROVE)]
        public IActionResult ExportProcessReport([FromRoute] int id)
        {
            try
            {
                var file = _receiveService.ExportProcessReport(id);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }

        [HttpPost("{id}/submit")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public async Task<ApiResponse> SubmitForApproval([FromRoute] int id)
        {
            try
            {
                await _receiveService.SubmitForApproval(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
