using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.IntegrityCheck;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    [Route("api/v{version:apiVersion}/archive/integrity")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class IntegrityCheckController : BaseController
    {
        private readonly IIntegrityCheckService _integrityCheckService;

        public IntegrityCheckController(ILogger<IntegrityCheckController> logger, IIntegrityCheckService integrityCheckService) : base(logger)
        {
            _integrityCheckService = integrityCheckService;
        }

        [HttpGet("plan")]
        [Permission(PermissionConstants.FUNCTION_INTEGRITY_VIEW)]
        public ApiResponse FindPlans()
        {
            try
            {
                return new(_integrityCheckService.FindPlans());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("plan/{year:int}")]
        [Permission(PermissionConstants.FUNCTION_INTEGRITY_VIEW)]
        public ApiResponse FindPlanByYear([FromRoute] int year)
        {
            try
            {
                return new(_integrityCheckService.FindPlanByYear(year));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("plan")]
        [Permission(PermissionConstants.FUNCTION_INTEGRITY_UPDATE)]
        public ApiResponse SavePlan([FromBody] SaveIntegrityCheckPlanDto dto)
        {
            try
            {
                return new(_integrityCheckService.SavePlan(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("fonds-status")]
        [Permission(PermissionConstants.FUNCTION_INTEGRITY_VIEW)]
        public ApiResponse FindFondsCheckStatus()
        {
            try
            {
                return new(_integrityCheckService.FindFondsCheckStatus());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("run")]
        [Permission(PermissionConstants.FUNCTION_INTEGRITY_VIEW)]
        public ApiResponse FindRunPaging([FromQuery] FindPagingIntegrityCheckRunDto dto)
        {
            try
            {
                return new(_integrityCheckService.FindRunPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("run")]
        [Permission(PermissionConstants.FUNCTION_INTEGRITY_UPDATE)]
        public ApiResponse StartRun([FromBody] StartIntegrityCheckRunDto dto)
        {
            try
            {
                return new(_integrityCheckService.StartRun(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("run/{id:int}")]
        [Permission(PermissionConstants.FUNCTION_INTEGRITY_VIEW)]
        public ApiResponse FindRun([FromRoute] int id)
        {
            try
            {
                return new(_integrityCheckService.FindRun(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("run/{id:int}/error")]
        [Permission(PermissionConstants.FUNCTION_INTEGRITY_VIEW)]
        public ApiResponse FindRunErrors([FromRoute] int id, [FromQuery] FindPagingIntegrityCheckErrorDto dto)
        {
            try
            {
                return new(_integrityCheckService.FindRunErrors(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("error/{id:long}/fixed")]
        [Permission(PermissionConstants.FUNCTION_INTEGRITY_UPDATE)]
        public ApiResponse MarkErrorFixed([FromRoute] long id, [FromBody] MarkIntegrityCheckErrorFixedDto dto)
        {
            try
            {
                _integrityCheckService.MarkErrorFixed(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("run/{id:int}/proposal")]
        [Permission(PermissionConstants.FUNCTION_INTEGRITY_UPDATE)]
        public ApiResponse SaveRunProposal([FromRoute] int id, [FromBody] SaveIntegrityCheckProposalDto dto)
        {
            try
            {
                _integrityCheckService.SaveRunProposal(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // Lỗi trả JSON ApiResponse với HTTP 200 như màn xem trước biểu mẫu
        [HttpGet("run/{id:int}/report")]
        [Permission(PermissionConstants.FUNCTION_INTEGRITY_VIEW)]
        public IActionResult ExportRunReport([FromRoute] int id)
        {
            try
            {
                var pdf = _integrityCheckService.ExportRunReport(id);
                Response.Headers.ContentDisposition = $"attachment; filename=\"{String.Format(IntegrityCheckConst.REPORT_FILE_NAME_FORMAT, id)}\"";
                return File(pdf, ArchiveConst.PDF_MIME_TYPE);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }
    }
}
