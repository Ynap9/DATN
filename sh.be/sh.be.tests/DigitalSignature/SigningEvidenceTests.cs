using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.applications.Base.Interfaces.External.DigitalSignature;
using sh.be.infrastructure.external.DigitalSignature.Base;
using sh.be.infrastructure.external.DigitalSignature.Implements;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Security.Cryptography.X509Certificates;

namespace sh.be.tests.DigitalSignature
{
    public class SigningEvidenceTests
    {
        private static readonly PdfSignerExternal PdfSigner = new(NullLogger<PdfSignerExternal>.Instance);

        private sealed class PkiRevocation : IRevocationExternal
        {
            private readonly TestPki _pki;
            private readonly TestOcspResponder _responder = new();

            public PkiRevocation(TestPki pki)
            {
                _pki = pki;
            }

            public Dictionary<string, int> Checks { get; } = new();
            public HashSet<string> FailingSubjects { get; } = [];
            public int CrlFetches { get; private set; }
            public bool FailCrl { get; set; }

            public Task<RevocationResultDto> CheckAsync(X509Certificate2 certificate, IReadOnlyList<X509Certificate2> issuers, CancellationToken cancellationToken)
            {
                Checks[certificate.Subject] = Checks.GetValueOrDefault(certificate.Subject) + 1;
                if (FailingSubjects.Contains(certificate.Subject))
                {
                    throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorCertificateStatusUnavailable);
                }

                var issuerKey = issuers[0].Subject == _pki.Intermediate.Subject ? _pki.IntermediateKey : _pki.RootKey;
                return Task.FromResult(new RevocationResultDto
                {
                    Status = RevocationConst.RESULT_GOOD,
                    ProducedAtUtc = DateTime.UtcNow,
                    ThisUpdateUtc = DateTime.UtcNow,
                    NextUpdateUtc = DateTime.UtcNow.AddHours(3),
                    ResponseBytes = _responder.RespondFor(certificate, issuers[0], issuerKey),
                });
            }

            public Task<CrlResultDto> FetchCrlAsync(X509Certificate2 certificate, X509Certificate2 issuer, CancellationToken cancellationToken)
            {
                CrlFetches++;
                if (FailCrl)
                {
                    throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorCertificateStatusUnavailable);
                }
                return Task.FromResult(new CrlResultDto { Bytes = [0x30, 0x00], ThisUpdateUtc = DateTime.UtcNow, NextUpdateUtc = DateTime.UtcNow.AddDays(1) });
            }
        }

        // Máy TSA giả trả lại token của file mẫu
        private sealed class FixedTimestamp(byte[]? token) : ITimestampExternal
        {
            public int Requests { get; private set; }

            public Task<byte[]> RequestTokenAsync(byte[] signature, CancellationToken cancellationToken)
            {
                Requests++;
                return token != null ? Task.FromResult(token) : throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTimestampFailed);
            }

            public DateTime? ReadTimeUtc(byte[] timestampToken)
            {
                return null;
            }
        }

        private static SigningEvidenceExternal CreateCollector(TestPki pki, PkiRevocation revocation, ITimestampExternal? timestamp = null)
        {
            var certificateValidator = new CertificateValidatorExternal(Options.Create(pki.Settings), revocation, NullLogger<CertificateValidatorExternal>.Instance);
            return new SigningEvidenceExternal(certificateValidator, revocation, timestamp ?? new FixedTimestamp(null), TimeProvider.System, NullLogger<SigningEvidenceExternal>.Instance);
        }

        private static SignatureValidatorExternal CreateValidator(TestPki pki, PkiRevocation revocation)
        {
            var certificateValidator = new CertificateValidatorExternal(Options.Create(pki.Settings), revocation, NullLogger<CertificateValidatorExternal>.Instance);
            return new SignatureValidatorExternal(certificateValidator, revocation, Options.Create(pki.Settings), NullLogger<SignatureValidatorExternal>.Instance);
        }

        private static byte[] SignedToken(TestPki pki, out byte[] signedPdf)
        {
            signedPdf = SignedPdfFactory.SignWithTimestamp(pki, TestPdfFactory.CreateWithXrefTable());
            var signature = PdfSignatureReader.ReadAll(signedPdf).Single();
            var cms = new System.Security.Cryptography.Pkcs.SignedCms();
            cms.Decode(signature.Cms);
            var tokenAttribute = cms.SignerInfos[0].UnsignedAttributes.Cast<System.Security.Cryptography.CryptographicAttributeObject>()
                .Single(attribute => attribute.Oid!.Value == PdfSigningConst.OID_SIGNATURE_TIMESTAMP_TOKEN).Values[0];
            return tokenAttribute.RawData;
        }

        [Fact]
        public async Task CollectAsync_GathersChainOcspAndCrlOfSignerAndTimestampAuthority()
        {
            using var pki = new TestPki();
            var revocation = new PkiRevocation(pki);
            var token = SignedToken(pki, out _);

            var evidence = await CreateCollector(pki, revocation).CollectAsync(pki.Leaf, token, DateTime.UtcNow.AddMinutes(-1), CancellationToken.None);

            Assert.Equal(4, evidence.Certificates.Count);
            Assert.Contains(evidence.Certificates, item => item.SequenceEqual(pki.Leaf.RawData));
            Assert.Contains(evidence.Certificates, item => item.SequenceEqual(pki.Intermediate.RawData));
            Assert.Contains(evidence.Certificates, item => item.SequenceEqual(pki.Root.RawData));
            Assert.Contains(evidence.Certificates, item => item.SequenceEqual(pki.TsaCertificate.RawData));
            Assert.Equal(3, evidence.Ocsps.Count);
            Assert.NotEmpty(evidence.Crls);
            Assert.NotNull(evidence.SignerOcspProducedAtUtc);
        }

        [Fact]
        public async Task CollectAsync_ReusesOcspOfFilesThatReceivedTokenBeforeTheRequestAndAsksAgainForLaterTokens()
        {
            using var pki = new TestPki();
            var revocation = new PkiRevocation(pki);
            var collector = CreateCollector(pki, revocation);
            var token = SignedToken(pki, out _);
            var tokenReceivedUtc = DateTime.UtcNow.AddSeconds(-1);

            await collector.CollectAsync(pki.Leaf, token, tokenReceivedUtc, CancellationToken.None);
            await collector.CollectAsync(pki.Leaf, token, tokenReceivedUtc, CancellationToken.None);
            Assert.Equal(1, revocation.Checks[pki.Leaf.Subject]);
            Assert.Equal(2, revocation.CrlFetches);

            await collector.CollectAsync(pki.Leaf, token, DateTime.UtcNow.AddSeconds(5), CancellationToken.None);
            Assert.Equal(2, revocation.Checks[pki.Leaf.Subject]);
        }

        [Fact]
        public async Task CollectAsync_ThrowsWhenOcspOfSignerOrIntermediateIsUnavailable()
        {
            using var pki = new TestPki();
            var token = SignedToken(pki, out _);

            foreach (var subject in new[] { pki.Leaf.Subject, pki.Intermediate.Subject })
            {
                var revocation = new PkiRevocation(pki);
                revocation.FailingSubjects.Add(subject);

                var exception = await Assert.ThrowsAsync<UserFriendlyException>(
                    () => CreateCollector(pki, revocation).CollectAsync(pki.Leaf, token, DateTime.UtcNow.AddMinutes(-1), CancellationToken.None));

                Assert.Equal(ErrorCodes.DigitalSignatureErrorCertificateStatusUnavailable, exception.ErrorCode);
            }
        }

        [Fact]
        public async Task CollectAsync_KeepsSignerEvidenceWhenCrlOrTimestampAuthorityEvidenceFails()
        {
            using var pki = new TestPki();
            var revocation = new PkiRevocation(pki) { FailCrl = true };
            revocation.FailingSubjects.Add(pki.TsaCertificate.Subject);
            var token = SignedToken(pki, out _);

            var evidence = await CreateCollector(pki, revocation).CollectAsync(pki.Leaf, token, DateTime.UtcNow.AddMinutes(-1), CancellationToken.None);

            Assert.Equal(3, evidence.Certificates.Count);
            Assert.Equal(2, evidence.Ocsps.Count);
            Assert.Empty(evidence.Crls);
        }

        [Fact]
        public async Task AppendDss_MakesSignedFileReachBLtWithoutAffectingIntegrity()
        {
            using var pki = new TestPki();
            var revocation = new PkiRevocation(pki);
            var token = SignedToken(pki, out var signedPdf);
            var evidence = await CreateCollector(pki, revocation).CollectAsync(pki.Leaf, token, DateTime.UtcNow.AddMinutes(-1), CancellationToken.None);

            var withDss = PdfSigner.AppendDss(signedPdf, evidence);

            Assert.Equal(signedPdf, withDss[..signedPdf.Length]);
            var report = (await CreateValidator(pki, revocation).ValidateAsync(withDss, false, true, CancellationToken.None)).Single();
            Assert.Equal(SignatureValidationConst.CONCLUSION_VALID, report.Conclusion);
            Assert.Equal(SignatureValidationConst.PADES_B_LT, report.PadesLevel);
            var dss = PdfSignatureReader.ReadDss(withDss);
            Assert.Equal(evidence.Certificates.Count, dss.Certificates.Count);
            Assert.Equal(evidence.Ocsps.Count, dss.Ocsps.Count);
            Assert.Equal(evidence.Crls.Count, dss.Crls.Count);
        }

        [Fact]
        public async Task CollectBeforeSigningAsync_ProbesTimestampAuthorityOnceAndReusesFreshOcsp()
        {
            using var pki = new TestPki();
            var revocation = new PkiRevocation(pki);
            var token = SignedToken(pki, out _);
            var timestamp = new FixedTimestamp(token);
            var collector = CreateCollector(pki, revocation, timestamp);

            var evidence = await collector.CollectBeforeSigningAsync(pki.Leaf, CancellationToken.None);
            await collector.CollectBeforeSigningAsync(pki.Leaf, CancellationToken.None);

            Assert.Equal(1, timestamp.Requests);
            Assert.Equal(1, revocation.Checks[pki.Leaf.Subject]);
            Assert.Equal(4, evidence.Certificates.Count);
            Assert.True(collector.CoversTimestamp(evidence, token));
        }

        [Fact]
        public async Task CollectBeforeSigningAsync_KeepsSignerEvidenceWhenTimestampProbeFails()
        {
            using var pki = new TestPki();
            var revocation = new PkiRevocation(pki);
            var token = SignedToken(pki, out _);
            var collector = CreateCollector(pki, revocation);

            var evidence = await collector.CollectBeforeSigningAsync(pki.Leaf, CancellationToken.None);

            Assert.Equal(3, evidence.Certificates.Count);
            Assert.False(collector.CoversTimestamp(evidence, token));
        }

        [Fact]
        public async Task Prepare_WritesValidationDataInsideSignedPartSoNothingIsAppendedAfterSignature()
        {
            using var pki = new TestPki();
            var revocation = new PkiRevocation(pki);
            var evidence = await CreateCollector(pki, revocation, new FixedTimestamp(SignedToken(pki, out _))).CollectBeforeSigningAsync(pki.Leaf, CancellationToken.None);

            var signed = SignedPdfFactory.SignWithTimestamp(pki, TestPdfFactory.CreateWithXrefTable(), evidence: evidence);

            var range = PdfSignatureReader.ReadAll(signed).Single().ByteRange;
            Assert.Equal(signed.Length, range[2] + range[3]);
            Assert.Equal(evidence.Ocsps.Count, PdfSignatureReader.ReadDss(signed).Ocsps.Count);
            var report = (await CreateValidator(pki, revocation).ValidateAsync(signed, false, true, CancellationToken.None)).Single();
            Assert.Equal(SignatureValidationConst.CONCLUSION_VALID, report.Conclusion);
            Assert.Equal(SignatureValidationConst.PADES_B_LT, report.PadesLevel);
        }

        [Fact]
        public async Task AppendDss_MergesIntoExistingDssWhenAppendedTwice()
        {
            using var pki = new TestPki();
            var revocation = new PkiRevocation(pki);
            var token = SignedToken(pki, out var signedPdf);
            var evidence = await CreateCollector(pki, revocation).CollectAsync(pki.Leaf, token, DateTime.UtcNow.AddMinutes(-1), CancellationToken.None);

            var twice = PdfSigner.AppendDss(PdfSigner.AppendDss(signedPdf, evidence), new DssEvidenceDto { Certificates = [pki.Root.RawData] });

            var dss = PdfSignatureReader.ReadDss(twice);
            Assert.Equal(evidence.Certificates.Count + 1, dss.Certificates.Count);
            Assert.Equal(evidence.Ocsps.Count, dss.Ocsps.Count);
            var report = (await CreateValidator(pki, revocation).ValidateAsync(twice, false, true, CancellationToken.None)).Single();
            Assert.Equal(SignatureValidationConst.PADES_B_LT, report.PadesLevel);
        }
    }
}
