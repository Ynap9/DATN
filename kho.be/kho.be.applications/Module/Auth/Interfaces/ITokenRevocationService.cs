namespace kho.be.applications.Module.Auth.Interfaces
{
    // Thu hồi phiên đăng nhập bằng bảng token của OpenIddict (không dùng Redis); middleware kiểm trạng thái ở mỗi request
    public interface ITokenRevocationService
    {
        Task RevokeUserTokensAsync(string userId);
        Task RevokeAuthorizationAsync(string authorizationId);
        bool IsRevoked(string? authorizationId, string? tokenId);
    }
}
