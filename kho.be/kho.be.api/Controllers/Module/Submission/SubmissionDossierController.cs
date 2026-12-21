using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Submission
{
    // Hồ sơ quá trình thu nộp: viên chức tiếp nhận là người lập (TT05 Đ25.5d), cần ThuNop.Receive; người phê duyệt chỉ xem
    [Route("api/v{version:apiVersion}/submission/process-dossier")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SubmissionDossierController : BaseController
    {
        private readonly ISubmissionDossierService _dossierService;

        public SubmissionDossierController(ILogger<SubmissionDossierController> logger, ISubmissionDossierService dossierService) : base(logger)
        {
            _dossierService = dossierService;
        }

        [HttpGet("{id}")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, PermissionConstants.FUNCTION_SUBMISSION_APPROVE, PermissionConstants.FUNCTION_SUBMISSION_REPORT_VIEW)]
        public ApiResponse FindProcessDossier([FromRoute] int id)
        {
            try
            {
                return new(_dossierService.FindProcessDossier(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/file")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE, PermissionConstants.FUNCTION_SUBMISSION_APPROVE, PermissionConstants.FUNCTION_SUBMISSION_REPORT_VIEW)]
        public async Task<IActionResult> DownloadProcessFile([FromRoute] int id, [FromQuery] int group, [FromQuery] int? refId)
        {
            try
            {
                var file = await _dossierService.DownloadProcessFile(id, group, refId);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }

        [HttpGet("{id}/zip")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse FindProcessZip([FromRoute] int id)
        {
            try
            {
                return new(_dossierService.FindProcessZip(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/report")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public async Task<ApiResponse> SendReport([FromRoute] int id)
        {
            try
            {
                return new(await _dossierService.SendReport(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id}/zip")]
        [Permission(PermissionConstants.FUNCTION_SUBMISSION_RECEIVE)]
        public ApiResponse RequestProcessZip([FromRoute] int id)
        {
            try
            {
                return new(_dossierService.RequestProcessZip(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
