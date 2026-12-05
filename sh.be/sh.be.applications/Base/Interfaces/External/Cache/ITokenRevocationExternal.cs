namespace sh.be.applications.Base.Interfaces.External.Cache
{
    public interface ITokenRevocationExternal
    {
        Task RevokeTokenAsync(string tokenId, DateTimeOffset expiresAt);
        Task RevokeUserTokensAsync(string userId);
        bool IsRevoked(string? tokenId, string? userId, DateTimeOffset issuedAt);
    }
}
