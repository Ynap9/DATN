using kho.be.applications.Module.Auth.Interfaces;
using kho.be.shared.Constants.Auth;
using kho.be.shared.HttpRequest;
using kho.be.shared.HttpRequest.Error;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace kho.be.api.Middlewares
{
    // Chặn access token của phiên đã đăng xuất / bị thu hồi (xoá tài khoản, đổi mật khẩu, đổi vai trò): JWT tự kiểm hạn nên vẫn hợp lệ
    // tới khi hết hạn, phải tra trạng thái authorization trong DB. Đặt sau UseAuthentication
    public class TokenRevocationMiddleware
    {
        private readonly RequestDelegate _next;

        public TokenRevocationMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, ITokenRevocationService tokenRevocationService)
        {
            // Scheme mặc định là Cookie nên context.User chưa có claim JWT; handler JwtBearer đệm kết quả trong request nên [Authorize] sau đó không xác thực lại
            var result = await context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
            if (result.Succeeded
                && tokenRevocationService.IsRevoked(result.Principal.GetClaim(Claims.Private.AuthorizationId), result.Principal.GetClaim(Claims.Private.TokenId)))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new ApiResponse(StatusCodeE.Error, null, ErrorCodes.Unauthorized, AuthServerConstants.REVOKED_TOKEN_MESSAGE));
                return;
            }
            await _next(context);
        }
    }
}
