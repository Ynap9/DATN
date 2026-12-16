using kho.be.applications.Base.Dtos.DigitalSignature;
using System.Security.Cryptography.X509Certificates;

namespace kho.be.applications.Base.Interfaces.External.DigitalSignature
{
    public interface ICertificateValidatorExternal
    {
        X509Certificate2 LoadTrusted(string base64, DateTime verificationTimeUtc);
        bool IsTrusted(X509Certificate2 certificate, DateTime verificationTimeUtc);
        List<X509Certificate2> BuildTrustedChain(X509Certificate2 certificate, DateTime verificationTimeUtc, bool includeRoot = false);
        PinnedCaSummaryDto GetPinnedSummary();
        Task<RevocationResultDto?> CheckPinnedOcspAsync(CancellationToken cancellationToken);
        Task<CertificateCheckDto> CheckForSigningAsync(X509Certificate2 certificate, DateTime verificationTimeUtc, CancellationToken cancellationToken);
    }
}
