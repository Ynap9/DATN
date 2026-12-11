using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.applications.Module.Auth.Interfaces;

namespace kho.be.api.Controllers.Module.Auth
{
    [Route("api/v{version:apiVersion}/auth/permission")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class PermissionController : BaseController
    {
        private readonly IPermissionService _permissionService;

        public PermissionController(ILogger<PermissionController> logger, IPermissionService permissionService) : base(logger)
        {
            _permissionService = permissionService;
        }

        [HttpGet("")]
        [Permission(PermissionConstants.FUNCTION_PERMISSION_VIEW, PermissionConstants.FUNCTION_ROLE_ASSIGN_PERMISSION)]
        public ApiResponse GetListPermission()
        {
            try
            {
                return new(_permissionService.GetListPermission());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
