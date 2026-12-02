using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.applications.Base.Interfaces.External.DigitalSignature;
using sh.be.infrastructure.external.DigitalSignature.Implements;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Security.Cryptography.X509Certificates;

namespace sh.be.tests.DigitalSignature
{
    public class CertificateCheckTests
    {
        private sealed class ScriptedRevocation : IRevocationExternal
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

        private static CertificateValidatorExternal CreateValidator(TestPki pki, ScriptedRevocation revocation)
        {
            return new CertificateValidatorExternal(Options.Create(pki.Settings), revocation, NullLogger<CertificateValidatorExternal>.Instance);
        }

        [Fact]
        public void BuildTrustedChain_ReturnsSignerAndIntermediateWithoutRoot()
        {
            using var pki = new TestPki();

            var chain = CreateValidator(pki, new ScriptedRevocation()).BuildTrustedChain(pki.Leaf, DateTime.UtcNow);

            Assert.Equal([pki.Leaf.Thumbprint, pki.Intermediate.Thumbprint], chain.Select(c => c.Thumbprint));
        }

        [Fact]
        public void BuildTrustedChain_RejectsCertificateOutsidePinnedCas()
        {
            using var pki = new TestPki();
            using var other = new TestPki();

            var exception = Assert.Throws<UserFriendlyException>(() => CreateValidator(pki, new ScriptedRevocation()).BuildTrustedChain(other.Leaf, DateTime.UtcNow));

            Assert.Equal(ErrorCodes.DigitalSignatureErrorUntrustedCertificate, exception.ErrorCode);
        }

        [Fact]
        public async Task CheckForSigningAsync_ChecksSignerAndIntermediateAndSchedulesRecheckBeforeEarliestNextUpdate()
        {
            using var pki = new TestPki();
            var revocation = new ScriptedRevocation();
            var earliest = DateTime.UtcNow.AddHours(1);
            revocation.Results[pki.Intermediate.Subject] = new RevocationResultDto { Status = RevocationConst.RESULT_GOOD, NextUpdateUtc = earliest };

            var check = await CreateValidator(pki, revocation).CheckForSigningAsync(pki.Leaf, DateTime.UtcNow, CancellationToken.None);

            Assert.Equal([pki.Leaf.Subject, pki.Intermediate.Subject], revocation.CheckedSubjects);
            Assert.Equal(earliest.AddMinutes(-RevocationConst.REFRESH_BEFORE_MINUTES), check.NextCheckAtUtc);
        }

        [Theory]
        [InlineData(RevocationConst.RESULT_REVOKED, ErrorCodes.DigitalSignatureErrorCertificateRevoked)]
        [InlineData(RevocationConst.RESULT_UNKNOWN, ErrorCodes.DigitalSignatureErrorCertificateStatusUnavailable)]
        public async Task CheckForSigningAsync_RejectsRevokedOrUnknownIntermediate(int status, int expectedCode)
        {
            using var pki = new TestPki();
            var revocation = new ScriptedRevocation();
            revocation.Results[pki.Intermediate.Subject] = new RevocationResultDto { Status = status, NextUpdateUtc = DateTime.UtcNow.AddHours(3) };

            var exception = await Assert.ThrowsAsync<UserFriendlyException>(() => CreateValidator(pki, revocation).CheckForSigningAsync(pki.Leaf, DateTime.UtcNow, CancellationToken.None));

            Assert.Equal(expectedCode, exception.ErrorCode);
        }

        [Fact]
        public async Task CheckForSigningAsync_RejectsCertificateWithoutSigningKeyUsage()
        {
            using var pki = new TestPki(leafKeyUsage: X509KeyUsageFlags.KeyEncipherment);

            var exception = await Assert.ThrowsAsync<UserFriendlyException>(() => CreateValidator(pki, new ScriptedRevocation()).CheckForSigningAsync(pki.Leaf, DateTime.UtcNow, CancellationToken.None));

            Assert.Equal(ErrorCodes.DigitalSignatureErrorInvalidCertificate, exception.ErrorCode);
        }

        [Theory]
        [InlineData(false, 0)]
        [InlineData(true, ErrorCodes.DigitalSignatureErrorCertificatePolicyNotAllowed)]
        public async Task CheckForSigningAsync_WarnsOrRejectsForeignPolicyDependingOnEnforcement(bool enforce, int expectedCode)
        {
            using var pki = new TestPki(policy: "1.2.3.4");
            pki.Settings.Trust.EnforcePolicies = enforce;
            var validator = CreateValidator(pki, new ScriptedRevocation());

            if (enforce)
            {
                var exception = await Assert.ThrowsAsync<UserFriendlyException>(() => validator.CheckForSigningAsync(pki.Leaf, DateTime.UtcNow, CancellationToken.None));
                Assert.Equal(expectedCode, exception.ErrorCode);
            }
            else
            {
                Assert.NotNull(await validator.CheckForSigningAsync(pki.Leaf, DateTime.UtcNow, CancellationToken.None));
            }
        }

        [Fact]
        public void LoadTrusted_RejectsNonRsaCertificate()
        {
            using var pki = new TestPki(leafEcdsa: true);

            var exception = Assert.Throws<UserFriendlyException>(() => CreateValidator(pki, new ScriptedRevocation()).LoadTrusted(Convert.ToBase64String(pki.Leaf.RawData), DateTime.UtcNow));

            Assert.Equal(ErrorCodes.DigitalSignatureErrorCertificateNotRsa, exception.ErrorCode);
        }
    }
}
