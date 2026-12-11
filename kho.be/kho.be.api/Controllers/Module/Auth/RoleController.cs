using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.applications.Module.Auth.Dtos.Role;
using kho.be.applications.Module.Auth.Interfaces;

namespace kho.be.api.Controllers.Module.Auth
{
    [Route("api/v{version:apiVersion}/auth/role")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class RoleController : BaseController
    {
        private readonly IRoleService _roleService;

        public RoleController(ILogger<RoleController> logger, IRoleService roleService) : base(logger)
        {
            _roleService = roleService;
        }

        // Ô chọn vai trò ở màn người dùng nên người xem người dùng cũng gọi được
        [HttpGet("dropdown")]
        [Permission(PermissionConstants.FUNCTION_ROLE_VIEW, PermissionConstants.FUNCTION_USER_VIEW)]
        public ApiResponse GetListRoleDropDown()
        {
            try
            {
                return new(_roleService.GetRoleDropDown());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}")]
        [Permission(PermissionConstants.FUNCTION_ROLE_VIEW)]
        public ApiResponse FindById([FromRoute] int id)
        {
            try
            {
                return new(_roleService.FindById(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_ROLE_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingRoleDto dto)
        {
            try
            {
                return new(_roleService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("{id}/tree")]
        [Permission(PermissionConstants.FUNCTION_ROLE_VIEW)]
        public ApiResponse GetPermissionTree([FromRoute] int id)
        {
            try
            {
                return new(_roleService.GetPermissionTree(id));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("permission")]
        [Permission(PermissionConstants.FUNCTION_ROLE_ASSIGN_PERMISSION)]
        public ApiResponse UpdatePermission([FromBody] UpdateRolePermissionDto dto)
        {
            try
            {
                _roleService.UpdatePermission(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("")]
        [Permission(PermissionConstants.FUNCTION_ROLE_CREATE)]
        public ApiResponse Create([FromBody] CreateRoleDto dto)
        {
            try
            {
                _roleService.Create(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("{id}")]
        [Permission(PermissionConstants.FUNCTION_ROLE_DELETE)]
        public ApiResponse Delete([FromRoute] int id)
        {
            try
            {
                _roleService.Delete(id);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("{id}")]
        [Permission(PermissionConstants.FUNCTION_ROLE_UPDATE)]
        public ApiResponse Update([FromRoute] int id, [FromBody] UpdateRoleDto dto)
        {
            try
            {
                _roleService.Update(id, dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
