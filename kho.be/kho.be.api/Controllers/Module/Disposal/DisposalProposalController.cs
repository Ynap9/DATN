using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Disposal.Dtos.DisposalProposal;
using kho.be.applications.Module.Disposal.Interfaces;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Disposal
{
    [Route("api/v{version:apiVersion}/disposal/proposal")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class DisposalProposalController : BaseController
    {
        private readonly IDisposalProposalService _disposalProposalService;
        private readonly IDisposalExecutionService _disposalExecutionService;

        public DisposalProposalController(ILogger<DisposalProposalController> logger, IDisposalProposalService disposalProposalService,
            IDisposalExecutionService disposalExecutionService) : base(logger)
        {
            _disposalProposalService = disposalProposalService;
            _disposalExecutionService = disposalExecutionService;
        }

        [HttpGet]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingDisposalProposalDto dto)
        {
            try
            {
                return new(_disposalProposalService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_VIEW)]
        public ApiResponse FindById([FromRoute] int id)
        {
            try
            {
                return new(_disposalProposalService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_PROPOSE)]
        public ApiResponse Create([FromBody] CreateDisposalProposalDto dto)
        {
            try
            {
                return new(_disposalProposalService.Create(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id:int}")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_PROPOSE)]
        public ApiResponse Update([FromRoute] int id, [FromBody] UpdateDisposalProposalDto dto)
        {
            try
            {
                _disposalProposalService.Update(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/submit")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_PROPOSE)]
        public async Task<ApiResponse> Submit([FromRoute] int id)
        {
            try
            {
                await _disposalProposalService.Submit(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/return")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_APPRAISE)]
        public ApiResponse Return([FromRoute] int id, [FromBody] ReturnDisposalProposalDto dto)
        {
            try
            {
                _disposalProposalService.Return(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/appraise")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_APPRAISE)]
        public ApiResponse Appraise([FromRoute] int id, [FromBody] AppraiseDisposalProposalDto dto)
        {
            try
            {
                _disposalProposalService.Appraise(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/appraisal-file")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_VIEW)]
        public IActionResult ExportAppraisal([FromRoute] int id)
        {
            try
            {
                var file = _disposalProposalService.ExportAppraisal(id);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                return Ok(OkException(ex));
            }
        }

        [HttpPost("{id:int}/decide")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_DECIDE)]
        [RequestSizeLimit(ArchiveConst.MAX_UPLOAD_BYTES)]
        [RequestFormLimits(MultipartBodyLengthLimit = ArchiveConst.MAX_UPLOAD_BYTES)]
        public async Task<ApiResponse> Decide([FromRoute] int id, [FromForm] DecideDisposalProposalDto dto)
        {
            try
            {
                await _disposalProposalService.Decide(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("{id:int}/execute")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_EXECUTE)]
        public ApiResponse Execute([FromRoute] int id, [FromBody] ExecuteDisposalProposalDto dto)
        {
            try
            {
                return new(_disposalExecutionService.Execute(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id:int}/decision-file")]
        [Permission(PermissionConstants.FUNCTION_DISPOSAL_VIEW)]
        public ApiResponse FindDecisionFileUrl([FromRoute] int id)
        {
            try
            {
                return new(_disposalProposalService.FindDecisionFileUrl(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
