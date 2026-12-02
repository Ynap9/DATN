using sh.be.applications.Base.Dtos.DigitalSignature;
using System.Security.Cryptography.X509Certificates;

namespace sh.be.applications.Base.Interfaces.External.DigitalSignature
{
    public interface ISigningEvidenceExternal
    {
        Task<DssEvidenceDto> CollectAsync(X509Certificate2 signer, byte[] timestampToken, DateTime timestampReceivedUtc, CancellationToken cancellationToken);
    }
}
