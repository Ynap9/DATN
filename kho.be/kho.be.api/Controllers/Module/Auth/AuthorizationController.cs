using Asp.Versioning;
using kho.be.api.Services;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Core.Dtos.AuditLog;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Auth.Entities;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using System.Collections.Immutable;
using System.Security.Claims;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace kho.be.api.Controllers.Module.Auth
{
    [Route("")]
    [ApiController]
    [ApiVersionNeutral]
    public class AuthorizationController : Controller
    {
        private static readonly string[] GrantableScopes = [Scopes.OpenId, Scopes.Email, Scopes.Profile, Scopes.Roles, Scopes.OfflineAccess];

        private readonly IOpenIddictApplicationManager _applicationManager;
        private readonly IOpenIddictAuthorizationManager _authorizationManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly IPermissionService _permissionService;
        private readonly IAuditLogService _auditLogService;
        private readonly ITokenRevocationService _tokenRevocationService;
        private readonly ILogger<AuthorizationController> _logger;

        public AuthorizationController(IOpenIddictApplicationManager applicationManager, IOpenIddictAuthorizationManager authorizationManager,
            UserManager<AppUser> userManager, IPermissionService permissionService, IAuditLogService auditLogService,
            ITokenRevocationService tokenRevocationService, ILogger<AuthorizationController> logger)
        {
            _applicationManager = applicationManager;
            _authorizationManager = authorizationManager;
            _userManager = userManager;
            _permissionService = permissionService;
            _auditLogService = auditLogService;
            _tokenRevocationService = tokenRevocationService;
            _logger = logger;
        }

        // Cấp token theo grant: client_credentials (máy chủ web thi công)(tạm dừng), password (đăng nhập), refresh_token, authorization_code.
        // OpenIddict đã kiểm client_id / secret trước khi vào đây
        [HttpPost("~/connect/token"), Produces("application/json")]
        public async Task<IActionResult> Exchange()
        {
            var request = HttpContext.GetOpenIddictServerRequest()
                ?? throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");
            _logger.LogInformation($"{nameof(Exchange)} grantType={request.GrantType}, clientId={request.ClientId}");
            try
            {
                /*if (request.IsClientCredentialsGrantType())
                {
                    var application = await _applicationManager.FindByClientIdAsync(request.ClientId!)
                        ?? throw new InvalidOperationException("The application cannot be found.");
                    var identity = new ClaimsIdentity(TokenValidationParameters.DefaultAuthenticationType, Claims.Name, Claims.Role);
                    identity.SetClaim(Claims.Subject, await _applicationManager.GetClientIdAsync(application));
                    identity.SetClaim(Claims.Name, await _applicationManager.GetDisplayNameAsync(application));
                    identity.SetDestinations(static _ => [Destinations.AccessToken]);
                    return SignIn(new ClaimsPrincipal(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
                }*/
                if (request.IsPasswordGrantType())
                {
                    return await ExchangePasswordAsync(request);
                }
                if (request.IsRefreshTokenGrantType() || request.IsAuthorizationCodeGrantType())
                {
                    var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
                    var user = await FindActiveUserAsync(result.Principal!.GetClaim(Claims.Subject)!);
                    // Đổi mật khẩu / xoá tài khoản đổi security stamp: refresh token cấp trước đó hết dùng được
                    if (result.Principal!.GetClaim(CustomClaimTypes.SecurityStamp) != await _userManager.GetSecurityStampAsync(user))
                    {
                        throw new UserFriendlyException(ErrorCodes.Unauthorized, AuthServerConstants.SESSION_EXPIRED_MESSAGE);
                    }
                    var identity = await BuildUserIdentityAsync(user, result.Principal!.GetScopes());
                    // Giữ authorization của phiên để đăng xuất / thu hồi theo phiên vẫn chặn được token mới cấp
                    identity.SetAuthorizationId(result.Principal!.GetAuthorizationId());
                    return SignIn(new ClaimsPrincipal(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
                }
            }
            catch (UserFriendlyException ex)
            {
                _logger.LogWarning($"{nameof(Exchange)} grantType={request.GrantType}: {ex.Message}");
                return ForbidGrant(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Exchange)} grantType={request.GrantType}");
                return ForbidGrant(ErrorMessages.GetMessage(ErrorCodes.InternalServerError));
            }
            return BadRequest(new OpenIddictResponse
            {
                Error = Errors.UnsupportedGrantType,
                ErrorDescription = "The specified grant type is not supported.",
            });
        }

        // Đăng xuất phiên đang bấm: thu hồi authorization của phiên và mọi token của nó (gồm refresh token), thiết bị khác giữ đăng nhập;
        // token thiếu, sai hay hết hạn vẫn xoá cookie và trả Ok
        [HttpPost("~/connect/logout")]
        public async Task<IActionResult> Logout([FromServices] IOpenIddictTokenManager tokenManager, [FromServices] IOptionsMonitor<OpenIddictServerOptions> serverOptions)
        {
            try
            {
                string? authorizationId = null;
                var accessResult = await HttpContext.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
                if (accessResult.Succeeded)
                {
                    authorizationId = accessResult.Principal.GetClaim(Claims.Private.AuthorizationId);
                }
                // Cookie access token đã hết hạn nhưng cookie refresh còn: giải mã refresh token bằng khoá của máy chủ OpenIddict
                // rồi tra bản ghi token trong DB để lấy authorization của phiên
                var refreshToken = Request.Cookies[WebSessionConstants.REFRESH_TOKEN_COOKIE];
                if (authorizationId == null && !String.IsNullOrEmpty(refreshToken))
                {
                    var options = serverOptions.CurrentValue;
                    var refreshResult = await new JsonWebTokenHandler().ValidateTokenAsync(refreshToken, new TokenValidationParameters
                    {
                        IssuerSigningKeys = options.SigningCredentials.Select(credential => credential.Key),
                        TokenDecryptionKeys = options.EncryptionCredentials.Select(credential => credential.Key),
                        ValidateIssuer = false,
                        ValidateAudience = false,
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero,
                    });
                    if (refreshResult.IsValid
                        && refreshResult.Claims.TryGetValue(Claims.Private.TokenId, out var refreshTokenId)
                        && await tokenManager.FindByIdAsync(refreshTokenId.ToString()!) is { } refreshTokenEntry)
                    {
                        authorizationId = await tokenManager.GetAuthorizationIdAsync(refreshTokenEntry);
                    }
                }
                if (!String.IsNullOrEmpty(authorizationId))
                {
                    await _tokenRevocationService.RevokeAuthorizationAsync(authorizationId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Logout)}: không thu hồi được token của phiên");
            }
            WebSessionCookies.Clear(HttpContext);
            return Ok();
        }

        // Trang uỷ quyền cho luồng code + PKCE (để sẵn): chưa đăng nhập bằng cookie thì chuyển đi đăng nhập, có rồi thì cấp code
        [HttpGet("~/connect/authorize")]
        public async Task<IActionResult> ConnectAuthorize()
        {
            var request = HttpContext.GetOpenIddictServerRequest()
                ?? throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");
            var cookieResult = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            var userId = cookieResult.Principal?.GetClaim(Claims.Subject);
            if (!cookieResult.Succeeded || string.IsNullOrEmpty(userId))
            {
                return Challenge(new AuthenticationProperties { RedirectUri = Request.PathBase + Request.Path + Request.QueryString },
                    CookieAuthenticationDefaults.AuthenticationScheme);
            }
            try
            {
                var user = await FindActiveUserAsync(userId);
                var identity = await BuildUserIdentityAsync(user, request.GetScopes());
                return SignIn(new ClaimsPrincipal(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            }
            catch (UserFriendlyException ex)
            {
                return ForbidGrant(ex.Message);
            }
        }

        // Đăng nhập bằng tên + mật khẩu; ghi nhật ký cả lần thất bại. Tạo authorization tường minh để access token mang oi_au_id,
        // middleware thu hồi và đăng xuất dựa vào nó (OpenIddict chỉ tự tạo authorization khi có refresh token)
        private async Task<IActionResult> ExchangePasswordAsync(OpenIddictRequest request)
        {
            var username = request.Username!;
            var application = await _applicationManager.FindByClientIdAsync(request.ClientId ?? String.Empty)
                ?? throw new UserFriendlyException(ErrorCodes.BadRequest, "Thiếu client_id hợp lệ");
            var user = await _userManager.FindByNameAsync(username);
            // Tài khoản đã xoá mềm báo và ghi nhật ký như tài khoản không tồn tại
            if (user == null || user.Deleted)
            {
                WriteLoginAudit(null, AuditLogConstants.ACTION_LOGIN_FAILED, $"Đăng nhập thất bại: tài khoản {username} không tồn tại");
                throw new UserFriendlyException(ErrorCodes.NotFound, AuthServerConstants.ACCOUNT_NOT_FOUND_MESSAGE);
            }
            if (await _userManager.IsLockedOutAsync(user))
            {
                WriteLoginAudit(user.Id, AuditLogConstants.ACTION_LOGIN_FAILED, $"Đăng nhập thất bại: tài khoản {username} đang bị khóa");
                throw new UserFriendlyException(ErrorCodes.Unauthorized, AuthServerConstants.ACCOUNT_LOCKED_MESSAGE);
            }
            if (!await _userManager.CheckPasswordAsync(user, request.Password!))
            {
                WriteLoginAudit(user.Id, AuditLogConstants.ACTION_LOGIN_FAILED, $"Đăng nhập thất bại: tài khoản {username} nhập sai mật khẩu");
                throw new UserFriendlyException(ErrorCodes.AuthInvalidPassword, AuthServerConstants.INVALID_PASSWORD_MESSAGE);
            }

            var identity = await BuildUserIdentityAsync(user, request.GetScopes());
            var authorization = await _authorizationManager.CreateAsync(identity, user.Id, (await _applicationManager.GetIdAsync(application))!,
                AuthorizationTypes.AdHoc, identity.GetScopes());
            identity.SetAuthorizationId(await _authorizationManager.GetIdAsync(authorization));
            WriteLoginAudit(user.Id, AuditLogConstants.ACTION_LOGIN, $"Tài khoản {username} đăng nhập thành công");
            return SignIn(new ClaimsPrincipal(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        // Claim của người dùng trong token: sub, tên, tên đăng nhập, vai trò; security stamp chỉ nằm trong refresh token để so khi refresh
        private async Task<ClaimsIdentity> BuildUserIdentityAsync(AppUser user, ImmutableArray<string> requestedScopes)
        {
            var identity = new ClaimsIdentity(TokenValidationParameters.DefaultAuthenticationType, Claims.Name, Claims.Role);
            identity.SetClaim(Claims.Subject, user.Id);
            identity.SetClaim(Claims.Name, user.FullName);
            identity.SetClaim(Claims.Username, user.UserName);
            identity.SetClaim(CustomClaimTypes.SecurityStamp, await _userManager.GetSecurityStampAsync(user));
            foreach (var role in _permissionService.GetRoleNames(user.Id))
            {
                identity.AddClaim(new Claim(ClaimTypes.Role, role));
            }
            identity.SetScopes(GrantableScopes.Intersect(requestedScopes));
            identity.SetDestinations(claim => claim.Type switch
            {
                Claims.Name when claim.Subject!.HasScope(Scopes.Profile) => [Destinations.AccessToken, Destinations.IdentityToken],
                ClaimTypes.Role => [Destinations.AccessToken, Destinations.IdentityToken],
                CustomClaimTypes.SecurityStamp => [],
                _ => [Destinations.AccessToken],
            });
            return identity;
        }

        // Tài khoản đã xoá mềm coi như không tồn tại; tài khoản bị khoá không được cấp token mới
        private async Task<AppUser> FindActiveUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null || user.Deleted)
            {
                throw new UserFriendlyException(ErrorCodes.NotFound, AuthServerConstants.ACCOUNT_NOT_FOUND_MESSAGE);
            }
            if (await _userManager.IsLockedOutAsync(user))
            {
                throw new UserFriendlyException(ErrorCodes.Unauthorized, AuthServerConstants.ACCOUNT_LOCKED_MESSAGE);
            }
            return user;
        }

        private void WriteLoginAudit(string? userId, string action, string content)
        {
            _auditLogService.Create(new CreateAuditLogDto
            {
                UserId = userId,
                Action = action,
                ActionType = AuditLogConstants.ACTION_TYPE_LOGIN,
                Content = content,
            });
        }

        // Trả lỗi invalid_grant kèm câu cho người dùng theo chuẩn OAuth
        private IActionResult ForbidGrant(string message)
        {
            var properties = new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidGrant,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = message,
            });
            return Forbid(properties, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }
    }
}
