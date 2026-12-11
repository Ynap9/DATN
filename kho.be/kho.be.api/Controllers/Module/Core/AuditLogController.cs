using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.applications.Module.Core.Dtos.AuditLog;
using kho.be.applications.Module.Core.Interfaces;

namespace kho.be.api.Controllers.Module.Core
{
    [Route("api/v{version:apiVersion}/core/audit-log")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class AuditLogController : BaseController
    {
        private readonly IAuditLogService _auditLogService;

        public AuditLogController(ILogger<AuditLogController> logger, IAuditLogService auditLogService) : base(logger)
        {
            _auditLogService = auditLogService;
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_AUDIT_LOG_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingAuditLogDto dto)
        {
            try
            {
                return new(_auditLogService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}")]
        [Permission(PermissionConstants.FUNCTION_AUDIT_LOG_VIEW)]
        public ApiResponse FindById([FromRoute] long id)
        {
            try
            {
                return new(_auditLogService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
