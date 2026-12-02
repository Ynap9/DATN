using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.applications.Base.Interfaces.External.DigitalSignature;
using sh.be.shared.Constants.DigitalSignature;
using System.Security.Cryptography.X509Certificates;

namespace sh.be.tests.DigitalSignature
{
    public sealed class ScriptedRevocation : IRevocationExternal
    {
        public Dictionary<string, RevocationResultDto> Results { get; } = new();
        public List<string> CheckedSubjects { get; } = [];

        public Task<RevocationResultDto> CheckAsync(X509Certificate2 certificate, IReadOnlyList<X509Certificate2> issuers, CancellationToken cancellationToken)
        {
            CheckedSubjects.Add(certificate.Subject);
            return Task.FromResult(Results.TryGetValue(certificate.Subject, out var result)
                ? result
                : new RevocationResultDto { Status = RevocationConst.RESULT_GOOD, NextUpdateUtc = DateTime.UtcNow.AddHours(3) });
        }
    }
}
