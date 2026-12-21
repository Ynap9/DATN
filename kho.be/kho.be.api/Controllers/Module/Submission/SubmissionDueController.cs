using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Submission.Dtos.Due;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Submission
{
    // Nguồn nộp đến hạn: cơ quan nộp sắp / quá hạn nộp vào lưu trữ lịch sử
    [Route("api/v{version:apiVersion}/submission/due")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SubmissionDueController : BaseController
    {
        private readonly ISubmissionDueService _dueService;

        public SubmissionDueController(ILogger<SubmissionDueController> logger, ISubmissionDueService dueService) : base(logger)
        {
            _dueService = dueService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_DUE_VIEW)]
        public ApiResponse FindDuePaging([FromQuery] FindPagingSubmissionDueDto dto)
        {
            try
            {
                return new(_dueService.FindDuePaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("export")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_DUE_VIEW)]
        public IActionResult ExportDue([FromQuery] FindPagingSubmissionDueDto dto)
        {
            try
            {
                var file = _dueService.ExportDue(dto);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
