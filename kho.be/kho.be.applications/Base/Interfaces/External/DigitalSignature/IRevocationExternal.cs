using kho.be.applications.Base.Dtos.DigitalSignature;
using System.Security.Cryptography.X509Certificates;

namespace kho.be.applications.Base.Interfaces.External.DigitalSignature
{
    public interface IRevocationExternal
    {
        Task<RevocationResultDto> CheckAsync(X509Certificate2 certificate, IReadOnlyList<X509Certificate2> issuers, CancellationToken cancellationToken);
        Task<CrlResultDto> FetchCrlAsync(X509Certificate2 certificate, X509Certificate2 issuer, CancellationToken cancellationToken);
    }
}
