using kho.be.applications.Module.Auth.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using OpenIddict.Abstractions;
using OpenIddict.EntityFrameworkCore.Models;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace kho.be.applications.Module.Auth.Implements
{
    public class TokenRevocationService : ITokenRevocationService
    {
        private readonly KhoDbContext _khoDbContext;
        private readonly IOpenIddictAuthorizationManager _authorizationManager;
        private readonly IOpenIddictTokenManager _tokenManager;

        public TokenRevocationService(KhoDbContext khoDbContext, IOpenIddictAuthorizationManager authorizationManager, IOpenIddictTokenManager tokenManager)
        {
            _khoDbContext = khoDbContext;
            _authorizationManager = authorizationManager;
            _tokenManager = tokenManager;
        }

        // Thu hồi mọi phiên của người dùng (xoá tài khoản, đổi mật khẩu, đổi vai trò); gọi sau khi commit thao tác chính
        public async Task RevokeUserTokensAsync(string userId)
        {
            await foreach (var authorization in _authorizationManager.FindBySubjectAsync(userId))
            {
                var authorizationId = await _authorizationManager.GetIdAsync(authorization);
                if (authorizationId != null)
                {
                    await _tokenManager.RevokeByAuthorizationIdAsync(authorizationId);
                }
                await _authorizationManager.TryRevokeAsync(authorization);
            }
        }

        // Thu hồi một phiên (đăng xuất): authorization và mọi token cấp theo nó
        public async Task RevokeAuthorizationAsync(string authorizationId)
        {
            await _tokenManager.RevokeByAuthorizationIdAsync(authorizationId);
            var authorization = await _authorizationManager.FindByIdAsync(authorizationId);
            if (authorization != null)
            {
                await _authorizationManager.TryRevokeAsync(authorization);
            }
        }

        // Access token là JWT tự kiểm được nên vẫn hợp lệ tới khi hết hạn; tra trạng thái authorization ,token khôngcó authorization thì tra theo token
        public bool IsRevoked(string? authorizationId, string? tokenId)
        {
            if (!string.IsNullOrEmpty(authorizationId))
            {
                return _khoDbContext.Set<OpenIddictEntityFrameworkCoreAuthorization>()
                    .Any(a => a.Id == authorizationId && a.Status != Statuses.Valid);
            }
            if (!string.IsNullOrEmpty(tokenId))
            {
                return _khoDbContext.Set<OpenIddictEntityFrameworkCoreToken>()
                    .Any(t => t.Id == tokenId && t.Status == Statuses.Revoked);
            }
            return false;
        }
    }
}
