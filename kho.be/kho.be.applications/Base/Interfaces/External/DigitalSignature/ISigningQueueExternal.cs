using kho.be.applications.Base.Dtos.DigitalSignature;
using System.Security.Cryptography.X509Certificates;

namespace kho.be.applications.Base.Interfaces.External.DigitalSignature
{
    public interface ISigningQueueExternal
    {
        void OpenSession(int signingBatchId, X509Certificate2 certificate, DateTime nextCheckAtUtc);
        void CloseSession(int signingBatchId);
        bool IsSessionAlive(int signingBatchId);
        string? GetSessionThumbprint(int signingBatchId);
        DateTime GetNextCheckAtUtc(int signingBatchId);
        void SetNextCheckAtUtc(int signingBatchId, DateTime nextCheckAtUtc);
        X509Certificate2 CopySessionCertificate(int signingBatchId);
        Task<byte[]> RequestSignatureAsync(int signingBatchId, byte[] data, CancellationToken cancellationToken);
        Task<List<SignatureRequestDto>> TakeRequestsAsync(int signingBatchId, CancellationToken cancellationToken);
        void SubmitSignatures(int signingBatchId, List<SignatureResultDto> results);
    }
}
