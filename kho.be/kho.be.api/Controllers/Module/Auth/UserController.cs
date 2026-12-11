using Asp.Versioning;
using kho.be.api.Attributes;
using kho.be.api.Base;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Versioning;
using kho.be.shared.HttpRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using kho.be.applications.Module.Auth.Dtos.User;
using kho.be.applications.Module.Auth.Interfaces;

namespace kho.be.api.Controllers.Module.Auth
{
    [Route("api/v{version:apiVersion}/auth/user")]
    [ApiVersion(ApiVersionConstants.V1)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class UserController : BaseController
    {
        private readonly IUserService _userService;

        public UserController(ILogger<UserController> logger, IUserService userService) : base(logger)
        {
            _userService = userService;
        }

        [HttpGet("me")]
        public ApiResponse GetMe()
        {
            try
            {
                return new(_userService.GetMe());
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpGet("paging")]
        [Permission(PermissionConstants.FUNCTION_USER_VIEW)]
        public ApiResponse FindPaging([FromQuery] FindPagingUserDto dto)
        {
            try
            {
                return new(_userService.FindPaging(dto));
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPost("")]
        [Permission(PermissionConstants.FUNCTION_USER_CREATE)]
        public async Task<ApiResponse> Create([FromBody] CreateUserDto dto)
        {
            try
            {
                await _userService.Create(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        // Người dùng sửa thông tin của chính mình nên không cần quyền quản lý người dùng
        [HttpPut("")]
        public async Task<ApiResponse> Update([FromBody] UpdateUserDto dto)
        {
            try
            {
                await _userService.Update(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpDelete("{userId}")]
        [Permission(PermissionConstants.FUNCTION_USER_DELETE)]
        public async Task<ApiResponse> Delete([FromRoute] string userId)
        {
            try
            {
                await _userService.Delete(userId);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("change-password")]
        public async Task<ApiResponse> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            try
            {
                await _userService.ChangePassword(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }

        [HttpPut("role")]
        [Permission(PermissionConstants.FUNCTION_USER_UPDATE)]
        public async Task<ApiResponse> UpdateRoleUser([FromBody] UpdateRoleUserDto dto)
        {
            try
            {
                await _userService.UpdateRoleUser(dto);
                return new();
            }
            catch (Exception ex)
            {
                return OkException(ex);
            }
        }
    }
}
