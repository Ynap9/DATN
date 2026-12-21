using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.applications.Module.Archive.Dtos.SignatureCheck;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.api.Controllers.Module.Archive
{
    // Kiểm chữ ký số định kỳ, gia hạn dấu thời gian lưu trữ và lịch sử phiên bản văn bản
    [Route("api/v{version:apiVersion}/archive/signature-check")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class SignatureCheckController : BaseController
    {
        private readonly ISignatureCheckService _signatureCheckService;
        private readonly IArchiveDocumentService _archiveDocumentService;

        public SignatureCheckController(ILogger<SignatureCheckController> logger, ISignatureCheckService signatureCheckService,
            IArchiveDocumentService archiveDocumentService) : base(logger)
        {
            _signatureCheckService = signatureCheckService;
            _archiveDocumentService = archiveDocumentService;
        }

        [HttpPost("run")]
        [Permission(PermissionConstants.FUNCTION_SIGNATURE_CHECK_UPDATE)]
        public ApiResponse StartCheck([FromBody] StartSignatureCheckDto dto)
        {
            try
            {
                return new(_signatureCheckService.StartCheck(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("run/latest")]
        [Permission(PermissionConstants.FUNCTION_SIGNATURE_CHECK_VIEW)]
        public ApiResponse FindLatestRun([FromQuery] bool succeededOnly)
        {
            try
            {
                return new(_signatureCheckService.FindLatestRun(succeededOnly));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("run/paging")]
        [Permission(PermissionConstants.FUNCTION_SIGNATURE_CHECK_VIEW)]
        public ApiResponse FindRunPaging([FromQuery] FindPagingSignatureCheckRunDto dto)
        {
            try
            {
                return new(_signatureCheckService.FindRunPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("run/{id:int}")]
        [Permission(PermissionConstants.FUNCTION_SIGNATURE_CHECK_VIEW)]
        public ApiResponse FindRun([FromRoute] int id)
        {
            try
            {
                return new(_signatureCheckService.FindRun(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("run/{id:int}/item/paging")]
        [Permission(PermissionConstants.FUNCTION_SIGNATURE_CHECK_VIEW)]
        public ApiResponse FindItemPaging([FromRoute] int id, [FromQuery] FindPagingSignatureCheckItemDto dto)
        {
            try
            {
                return new(_signatureCheckService.FindItemPaging(id, dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("archive-timestamp")]
        [Permission(PermissionConstants.FUNCTION_SIGNATURE_CHECK_UPDATE)]
        public ApiResponse StartArchiveTimestamp([FromBody] StartArchiveTimestampDto dto)
        {
            try
            {
                return new(_signatureCheckService.StartArchiveTimestamp(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("document/{documentId:int}/version")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindDocumentVersions([FromRoute] int documentId)
        {
            try
            {
                return new(_archiveDocumentService.FindDocumentVersions(documentId));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("version/{id:int}/file-url")]
        [Permission(PermissionConstants.FUNCTION_ARCHIVE_VIEW)]
        public ApiResponse FindVersionFileUrl([FromRoute] int id)
        {
            try
            {
                return new(_archiveDocumentService.FindVersionFileUrl(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // Chạy ngay việc của job tháng để thử (chỉ Development)
        [HttpPost("dev-job")]
        [DevelopmentOnly]
        [Permission(PermissionConstants.FUNCTION_SIGNATURE_CHECK_UPDATE)]
        public ApiResponse DevJob()
        {
            try
            {
                _signatureCheckService.StartScheduled();
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
