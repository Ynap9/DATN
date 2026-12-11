using kho.be.shared.Constants.Auth;
using kho.be.shared.Settings;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace kho.be.api.Worker
{
    // Tạo client OpenIddict khi khởi động (bảng đã có nhờ migration chạy trước, không EnsureCreated); secret đọc từ cấu hình
    public class AuthWorker : IHostedService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly AuthServerSettings _authServerSettings;
        private readonly ILogger<AuthWorker> _logger;

        public AuthWorker(IServiceProvider serviceProvider, IOptions<AuthServerSettings> authServerSettings, ILogger<AuthWorker> logger)
        {
            _serviceProvider = serviceProvider;
            _authServerSettings = authServerSettings.Value;
            _logger = logger;
        }


        public async Task StartAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();

            // Web kho là client công khai (SPA) nên không có secret; code + PKCE để sẵn cho đăng nhập qua trang uỷ quyền
            if (await manager.FindByClientIdAsync(WebSessionConstants.WEB_CLIENT_ID, cancellationToken) is null)
            {
                await manager.CreateAsync(new OpenIddictApplicationDescriptor
                {
                    ClientId = WebSessionConstants.WEB_CLIENT_ID,
                    ClientSecret = _authServerSettings.ClientSecret,
                    ClientType = ClientTypes.Confidential,
                    RedirectUris = { new Uri(new Uri(_authServerSettings.AppUrl), AuthServerConstants.CALLBACK_PATH) },
                    Permissions =
                    {
                        Permissions.Endpoints.Token,
                        Permissions.Endpoints.Authorization,
                        Permissions.GrantTypes.Password,
                        Permissions.GrantTypes.RefreshToken,
                        Permissions.GrantTypes.AuthorizationCode,
                        Permissions.ResponseTypes.Code,
                        Permissions.Scopes.Roles,
                        Permissions.Scopes.Profile,
                        Permissions.Prefixes.Scope + Scopes.OfflineAccess,
                    },
                    Requirements = { Requirements.Features.ProofKeyForCodeExchange },
                }, cancellationToken);
            }

            /*// Máy chủ web thi công gọi sang kho bằng client_credentials; chưa có secret trong cấu hình thì bỏ qua, không tạo client không có secret
            if (string.IsNullOrWhiteSpace(_authServerSettings.Clients.ShThiCong.Secret))
            {
                _logger.LogWarning(AuthServerConstants.SH_THI_CONG_SECRET_MISSING_MESSAGE);
                return;
            }
            if (await manager.FindByClientIdAsync(AuthServerConstants.SH_THI_CONG_CLIENT_ID, cancellationToken) is null)
            {
                await manager.CreateAsync(new OpenIddictApplicationDescriptor
                {
                    ClientId = AuthServerConstants.SH_THI_CONG_CLIENT_ID,
                    ClientSecret = _authServerSettings.Clients.ShThiCong.Secret,
                    ClientType = ClientTypes.Confidential,
                    DisplayName = AuthServerConstants.SH_THI_CONG_DISPLAY_NAME,
                    Permissions =
                    {
                        Permissions.Endpoints.Token,
                        Permissions.GrantTypes.ClientCredentials,
                    },
                }, cancellationToken);
            }*/
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
