using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Org.BouncyCastle.Ocsp;
using sh.be.infrastructure.external.DigitalSignature.Implements;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Settings;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace sh.be.tests.DigitalSignature
{
    public class RevocationExternalTests
    {
        private sealed class StubHandler(Func<byte[], byte[]> respond) : HttpMessageHandler
        {
            public int Calls { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Calls++;
                var body = await request.Content!.ReadAsByteArrayAsync(cancellationToken);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(respond(body)) };
            }
        }

        private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
        {
            public HttpClient CreateClient(string name) => new(handler, false);
        }

        private static RevocationExternal CreateExternal(HttpMessageHandler handler, DigitalSignatureSettings? settings = null)
        {
            return new RevocationExternal(new StubFactory(handler), Options.Create(settings ?? new DigitalSignatureSettings { Revocation = { AllowedHosts = ["ocsp.test"] } }), TimeProvider.System,
                NullLogger<RevocationExternal>.Instance);
        }

        private static Task<sh.be.applications.Base.Dtos.DigitalSignature.RevocationResultDto> Check(TestPki pki, RevocationExternal external)
        {
            return external.CheckAsync(pki.Leaf, [pki.Intermediate, pki.Root], CancellationToken.None);
        }

        [Fact]
        public async Task CheckAsync_ReturnsGoodWithNextUpdate()
        {
            using var pki = new TestPki();
            var responder = new TestOcspResponder();
            var external = CreateExternal(new StubHandler(request => responder.Respond(request, pki.Intermediate, pki.IntermediateKey)));

            var result = await Check(pki, external);

            Assert.Equal(RevocationConst.RESULT_GOOD, result.Status);
            Assert.True(result.NextUpdateUtc > DateTime.UtcNow.AddHours(2));
            Assert.NotEmpty(result.ResponseBytes);
        }

        [Fact]
        public async Task CheckAsync_ReturnsRevokedAndUnknownStatuses()
        {
            using var pki = new TestPki();
            var responder = new TestOcspResponder { Status = new RevokedStatus(DateTime.UtcNow.AddHours(-1), 1) };
            var external = CreateExternal(new StubHandler(request => responder.Respond(request, pki.Intermediate, pki.IntermediateKey)));

            Assert.Equal(RevocationConst.RESULT_REVOKED, (await Check(pki, external)).Status);

            responder.Status = new UnknownStatus();
            Assert.Equal(RevocationConst.RESULT_UNKNOWN, (await Check(pki, external)).Status);
        }

        [Fact]
        public async Task CheckAsync_AcceptsResponseSignedByDelegatedResponderOfTheCa()
        {
            using var pki = new TestPki();
            using var responderKey = RSA.Create(2048);
            var responderRequest = new CertificateRequest("CN=Test OCSP", responderKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            responderRequest.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(RevocationConst.OID_OCSP_SIGNING)], false));
            using var responderCertificate = responderRequest.Create(pki.Intermediate, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1), RandomNumberGenerator.GetBytes(8)).CopyWithPrivateKey(responderKey);
            var responder = new TestOcspResponder { DelegatedCertificate = responderCertificate };
            var external = CreateExternal(new StubHandler(request => responder.Respond(request, pki.Intermediate, pki.IntermediateKey)));

            Assert.Equal(RevocationConst.RESULT_GOOD, (await Check(pki, external)).Status);
        }

        [Fact]
        public async Task CheckAsync_RejectsResponseSignedByUnknownKey()
        {
            using var pki = new TestPki();
            using var strangerKey = RSA.Create(2048);
            var responder = new TestOcspResponder { SignerKey = strangerKey };
            var external = CreateExternal(new StubHandler(request => responder.Respond(request, pki.Intermediate, pki.IntermediateKey)));

            var exception = await Assert.ThrowsAsync<UserFriendlyException>(() => Check(pki, external));

            Assert.Equal(ErrorCodes.DigitalSignatureErrorCertificateStatusUnavailable, exception.ErrorCode);
        }

        [Theory]
        [InlineData(false, null)]
        [InlineData(true, new byte[] { 1, 2, 3 })]
        public async Task CheckAsync_RejectsMissingOrDifferentNonce(bool echoNonce, byte[]? fixedNonce)
        {
            using var pki = new TestPki();
            var responder = new TestOcspResponder { EchoNonce = echoNonce, FixedNonce = fixedNonce };
            var external = CreateExternal(new StubHandler(request => responder.Respond(request, pki.Intermediate, pki.IntermediateKey)));

            var exception = await Assert.ThrowsAsync<UserFriendlyException>(() => Check(pki, external));

            Assert.Equal(ErrorCodes.DigitalSignatureErrorCertificateStatusUnavailable, exception.ErrorCode);
        }

        [Theory]
        [InlineData(3, true)]
        [InlineData(10, true)]
        [InlineData(20, false)]
        public async Task CheckAsync_ToleratesResponderClockAheadUpToFutureTolerance(int minutesAhead, bool accepted)
        {
            using var pki = new TestPki();
            var responder = new TestOcspResponder { ThisUpdateOffset = TimeSpan.FromMinutes(minutesAhead) };
            var external = CreateExternal(new StubHandler(request => responder.Respond(request, pki.Intermediate, pki.IntermediateKey)));

            if (accepted)
            {
                Assert.Equal(RevocationConst.RESULT_GOOD, (await Check(pki, external)).Status);
            }
            else
            {
                await Assert.ThrowsAsync<UserFriendlyException>(() => Check(pki, external));
            }
        }

        [Fact]
        public async Task CheckAsync_RejectsExpiredResponse()
        {
            using var pki = new TestPki();
            var responder = new TestOcspResponder { ThisUpdateOffset = TimeSpan.FromHours(-4), NextUpdateOffset = TimeSpan.FromHours(-1) };
            var external = CreateExternal(new StubHandler(request => responder.Respond(request, pki.Intermediate, pki.IntermediateKey)));

            await Assert.ThrowsAsync<UserFriendlyException>(() => Check(pki, external));
        }

        [Fact]
        public async Task CheckAsync_RejectsResponseExpiredBeyondClockSkewEvenWithWiderFutureTolerance()
        {
            using var pki = new TestPki();
            var responder = new TestOcspResponder { ThisUpdateOffset = TimeSpan.FromHours(-4), NextUpdateOffset = TimeSpan.FromMinutes(-10) };
            var external = CreateExternal(new StubHandler(request => responder.Respond(request, pki.Intermediate, pki.IntermediateKey)));

            await Assert.ThrowsAsync<UserFriendlyException>(() => Check(pki, external));
        }

        [Fact]
        public async Task CheckAsync_DoesNotCallHostOutsideAllowedList()
        {
            using var pki = new TestPki();
            var handler = new StubHandler(_ => []);
            var external = CreateExternal(handler, new DigitalSignatureSettings { Revocation = { AllowedHosts = ["ocsp.ca.gov.vn"] } });

            await Assert.ThrowsAsync<UserFriendlyException>(() => Check(pki, external));
            Assert.Equal(0, handler.Calls);
        }

        [Fact]
        public async Task CheckAsync_RetriesOnceThenReportsUnavailable()
        {
            using var pki = new TestPki();
            var handler = new StubHandler(_ => throw new HttpRequestException("down"));
            var external = CreateExternal(handler);

            var exception = await Assert.ThrowsAsync<UserFriendlyException>(() => Check(pki, external));

            Assert.Equal(ErrorCodes.DigitalSignatureErrorCertificateStatusUnavailable, exception.ErrorCode);
            Assert.Equal(RevocationConst.MAX_ATTEMPTS, handler.Calls);
        }
    }
}
