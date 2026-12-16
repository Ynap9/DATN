using kho.be.applications.Base.Dtos.DigitalSignature;
using System.Security.Cryptography.X509Certificates;

namespace kho.be.applications.Base.Interfaces.External.DigitalSignature
{
    public interface ISigningEvidenceExternal
    {
        Task<DssEvidenceDto> CollectBeforeSigningAsync(X509Certificate2 signer, CancellationToken cancellationToken);
        bool CoversTimestamp(DssEvidenceDto evidence, byte[] timestampToken);
        Task<DssEvidenceDto> CollectAsync(X509Certificate2 signer, byte[] timestampToken, DateTime timestampReceivedUtc, CancellationToken cancellationToken);
    }
}
