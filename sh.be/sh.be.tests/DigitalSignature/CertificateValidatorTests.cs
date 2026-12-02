using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.applications.Base.Interfaces.External.DigitalSignature;
using sh.be.infrastructure.external.DigitalSignature.Implements;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Settings;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace sh.be.tests.DigitalSignature
{
    public class CertificateValidatorTests
    {
        private sealed class NoRevocation : IRevocationExternal
        {
            public Task<RevocationResultDto> CheckAsync(X509Certificate2 certificate, IReadOnlyList<X509Certificate2> issuers, CancellationToken cancellationToken)
            {
                throw new NotSupportedException();
            }

            public Task<CrlResultDto> FetchCrlAsync(X509Certificate2 certificate, X509Certificate2 issuer, CancellationToken cancellationToken)
            {
                throw new NotSupportedException();
            }
        }

        private static CertificateValidatorExternal CreateValidator(DigitalSignatureSettings? settings = null)
        {
            return new CertificateValidatorExternal(Options.Create(settings ?? new DigitalSignatureSettings()), new NoRevocation(), NullLogger<CertificateValidatorExternal>.Instance);
        }

        private static X509Certificate2 LoadPinnedCa(string fileName)
        {
            return X509CertificateLoader.LoadCertificateFromFile(Path.Combine(AppContext.BaseDirectory, CertificateConst.CERTIFICATE_FOLDER, fileName));
        }

        [Fact]
        public void IsTrusted_RejectsSelfSignedCertificate()
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest("CN=Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));

            Assert.False(CreateValidator().IsTrusted(certificate, DateTime.UtcNow));
        }

        [Theory]
        [InlineData(CertificateConst.ROOT_G1_FILE_NAME)]
        [InlineData(CertificateConst.ROOT_G2_FILE_NAME)]
        [InlineData(CertificateConst.SUB_CA_G1_FILE_NAME)]
        [InlineData(CertificateConst.DCSCA_G2_FILE_NAME)]
        [InlineData(CertificateConst.CA_G2_FILE_NAME)]
        public void IsTrusted_AcceptsPinnedCaChain(string fileName)
        {
            using var certificate = LoadPinnedCa(fileName);

            Assert.True(CreateValidator().IsTrusted(certificate, DateTime.UtcNow));
        }

        [Fact]
        public void IsTrusted_RejectsCertificateWhenPinnedRootIsRemovedFromConfiguration()
        {
            var settings = new DigitalSignatureSettings();
            settings.Trust.Cas.AddRange(CertificateConst.DEFAULT_CAS.Where(ca => ca.File != CertificateConst.ROOT_G2_FILE_NAME));
            using var certificate = LoadPinnedCa(CertificateConst.CA_G2_FILE_NAME);

            Assert.False(CreateValidator(settings).IsTrusted(certificate, DateTime.UtcNow));
        }

        [Fact]
        public void IsTrusted_IgnoresPinWhoseHashDoesNotMatchFile()
        {
            var settings = new DigitalSignatureSettings();
            settings.Trust.Cas.AddRange(CertificateConst.DEFAULT_CAS.Select(ca => new CaPinSettings { File = ca.File, Sha256 = new string('0', 64), Role = ca.Role }));
            using var certificate = LoadPinnedCa(CertificateConst.CA_G2_FILE_NAME);

            Assert.False(CreateValidator(settings).IsTrusted(certificate, DateTime.UtcNow));
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-base64!")]
        public void LoadTrusted_RejectsInvalidCertificateText(string base64)
        {
            var exception = Assert.Throws<UserFriendlyException>(() => CreateValidator().LoadTrusted(base64, DateTime.UtcNow));

            Assert.Equal(ErrorCodes.DigitalSignatureErrorInvalidCertificate, exception.ErrorCode);
        }
    }
}
