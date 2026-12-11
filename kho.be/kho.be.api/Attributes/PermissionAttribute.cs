using kho.be.applications.Module.Auth.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace kho.be.api.Attributes
{
    // Cho qua khi người dùng có ít nhất một trong các quyền khai báo (SuperAdmin luôn qua)
    public class PermissionAttribute : AuthorizeAttribute, IAuthorizationFilter
    {
        public string[] Permissions { get; }

        public PermissionAttribute(params string[] permissions)
        {
            Permissions = permissions;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;
            if (user.Identity?.IsAuthenticated != true)
            {
                context.Result = new UnauthorizedResult();
                return;
            }
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue(Claims.Subject);
            if (string.IsNullOrEmpty(userId))
            {
                context.Result = new UnauthorizedResult();
                return;
            }
            var permissionService = context.HttpContext.RequestServices.GetRequiredService<IPermissionService>();
            if (!permissionService.HasAnyPermission(userId, Permissions))
            {
                context.Result = new ForbidResult(JwtBearerDefaults.AuthenticationScheme);
            }
        }
    }
}
