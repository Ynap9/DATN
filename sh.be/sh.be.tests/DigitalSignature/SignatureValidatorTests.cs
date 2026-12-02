using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Org.BouncyCastle.Ocsp;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.infrastructure.external.DigitalSignature.Base;
using sh.be.infrastructure.external.DigitalSignature.Implements;
using sh.be.shared.Constants.DigitalSignature;
using System.Text;

namespace sh.be.tests.DigitalSignature
{
    public class SignatureValidatorTests
    {
        private static SignatureValidatorExternal CreateValidator(TestPki pki, ScriptedRevocation? revocation = null)
        {
            revocation ??= new ScriptedRevocation();
            var certificateValidator = new CertificateValidatorExternal(Options.Create(pki.Settings), revocation, NullLogger<CertificateValidatorExternal>.Instance);
            return new SignatureValidatorExternal(certificateValidator, revocation, Options.Create(pki.Settings), NullLogger<SignatureValidatorExternal>.Instance);
        }

        private static int StatusOf(SignatureReportDto report, int code) => report.Conditions.Single(c => c.Code == code).Status;

        private static byte[] SamplePdf() => TestPdfFactory.CreateWithXrefTable();

        private static byte[] Dss(TestPki pki, TestOcspResponder responder, byte[] signedPdf)
        {
            return SignedPdfFactory.AppendDss(signedPdf, [pki.Leaf.RawData, pki.Intermediate.RawData],
                [responder.RespondFor(pki.Leaf, pki.Intermediate, pki.IntermediateKey), responder.RespondFor(pki.Intermediate, pki.Root, pki.RootKey)]);
        }

        [Fact]
        public async Task ValidateAsync_ReportsPassOnFourConditionsAndUnknownValidityWhenFileHasNoDss()
        {
            using var pki = new TestPki();
            var pdf = SignedPdfFactory.SignWithTimestamp(pki, SamplePdf());

            var report = (await CreateValidator(pki).ValidateAsync(pdf, false, false, CancellationToken.None)).Single();

            Assert.Equal(SignatureValidationConst.PADES_B_T, report.PadesLevel);
            Assert.Equal(SignatureValidationConst.CONCLUSION_UNKNOWN, report.Conclusion);
            Assert.Equal(SignatureValidationConst.STATUS_PASS, StatusOf(report, SignatureValidationConst.CONDITION_INTEGRITY));
            Assert.Equal(SignatureValidationConst.STATUS_PASS, StatusOf(report, SignatureValidationConst.CONDITION_SIGNER));
            Assert.Equal(SignatureValidationConst.STATUS_PASS, StatusOf(report, SignatureValidationConst.CONDITION_TIME));
            Assert.Equal(SignatureValidationConst.STATUS_UNKNOWN, StatusOf(report, SignatureValidationConst.CONDITION_VALIDITY));
            Assert.Equal(SignatureValidationConst.STATUS_PASS, StatusOf(report, SignatureValidationConst.CONDITION_CHAIN));
            Assert.False(report.SigningTimeAttributePresent);
            Assert.Equal("Test Signer", report.SignerName);
            Assert.NotNull(report.TimestampUtc);
        }

        [Fact]
        public async Task ValidateAsync_IsValidWhenOnlineOcspConfirmsStatus()
        {
            using var pki = new TestPki();
            var pdf = SignedPdfFactory.SignWithTimestamp(pki, SamplePdf());

            var report = (await CreateValidator(pki).ValidateAsync(pdf, true, false, CancellationToken.None)).Single();

            Assert.Equal(SignatureValidationConst.CONCLUSION_VALID, report.Conclusion);
            Assert.Equal(SignatureValidationConst.PADES_B_T, report.PadesLevel);
        }

        [Fact]
        public async Task ValidateAsync_ReachesBLtAndValidOfflineWhenDssCarriesOcspOfEveryCertificate()
        {
            using var pki = new TestPki();
            var pdf = Dss(pki, new TestOcspResponder(), SignedPdfFactory.SignWithTimestamp(pki, SamplePdf()));

            var report = (await CreateValidator(pki).ValidateAsync(pdf, false, false, CancellationToken.None)).Single();

            Assert.Equal(SignatureValidationConst.CONCLUSION_VALID, report.Conclusion);
            Assert.Equal(SignatureValidationConst.PADES_B_LT, report.PadesLevel);
            Assert.Equal(SignatureValidationConst.STATUS_PASS, StatusOf(report, SignatureValidationConst.CONDITION_INTEGRITY));
        }

        [Fact]
        public async Task ValidateAsync_FailsValidityWhenDssShowsSignerRevokedBeforeSigning()
        {
            using var pki = new TestPki();
            var signedAt = DateTimeOffset.UtcNow;
            var responder = new TestOcspResponder { Status = new RevokedStatus(signedAt.UtcDateTime.AddHours(-1), 1) };
            var pdf = Dss(pki, responder, SignedPdfFactory.SignWithTimestamp(pki, SamplePdf(), signedAt));

            var report = (await CreateValidator(pki).ValidateAsync(pdf, false, false, CancellationToken.None)).Single();

            Assert.Equal(SignatureValidationConst.CONCLUSION_INVALID, report.Conclusion);
            Assert.Equal(SignatureValidationConst.STATUS_FAIL, StatusOf(report, SignatureValidationConst.CONDITION_VALIDITY));
        }

        [Fact]
        public async Task ValidateAsync_FailsIntegrityWhenSignedContentIsModified()
        {
            using var pki = new TestPki();
            var pdf = SignedPdfFactory.SignWithTimestamp(pki, SamplePdf());
            pdf[10] ^= 0xFF;

            var report = (await CreateValidator(pki).ValidateAsync(pdf, false, false, CancellationToken.None)).Single();

            Assert.Equal(SignatureValidationConst.CONCLUSION_INVALID, report.Conclusion);
            Assert.Equal(SignatureValidationConst.STATUS_FAIL, StatusOf(report, SignatureValidationConst.CONDITION_INTEGRITY));
        }

        [Fact]
        public async Task ValidateAsync_ReportsUnknownIntegrityWhenUnclassifiedObjectIsAppendedAfterSignature()
        {
            using var pki = new TestPki();
            byte[] pdf = [.. SignedPdfFactory.SignWithTimestamp(pki, SamplePdf()), .. Encoding.Latin1.GetBytes("99 0 obj\n<< /Foo /Bar >>\nendobj\n")];

            var report = (await CreateValidator(pki).ValidateAsync(pdf, true, false, CancellationToken.None)).Single();

            Assert.Equal(SignatureValidationConst.STATUS_UNKNOWN, StatusOf(report, SignatureValidationConst.CONDITION_INTEGRITY));
            Assert.Equal(SignatureValidationConst.CONCLUSION_UNKNOWN, report.Conclusion);
        }

        [Fact]
        public async Task ValidateAsync_FailsChainAndTimeWhenSignerIsNotUnderPinnedRoots()
        {
            using var pki = new TestPki();
            using var other = new TestPki();
            var pdf = SignedPdfFactory.SignWithTimestamp(other, SamplePdf());

            var report = (await CreateValidator(pki).ValidateAsync(pdf, true, false, CancellationToken.None)).Single();

            Assert.Equal(SignatureValidationConst.CONCLUSION_INVALID, report.Conclusion);
            Assert.Equal(SignatureValidationConst.STATUS_FAIL, StatusOf(report, SignatureValidationConst.CONDITION_CHAIN));
            Assert.Equal(SignatureValidationConst.STATUS_FAIL, StatusOf(report, SignatureValidationConst.CONDITION_TIME));
        }

        [Fact]
        public async Task ValidateAsync_FlagsSigningTimeAndMissingTimestampOfForeignTools()
        {
            using var pki = new TestPki();
            var pdf = SignedPdfFactory.SignWithDotNetAndSigningTime(pki, SamplePdf());

            var report = (await CreateValidator(pki).ValidateAsync(pdf, false, false, CancellationToken.None)).Single();

            Assert.True(report.SigningTimeAttributePresent);
            Assert.Equal(SignatureValidationConst.PADES_B_B, report.PadesLevel);
            Assert.Equal(SignatureValidationConst.STATUS_UNKNOWN, StatusOf(report, SignatureValidationConst.CONDITION_TIME));
            Assert.Equal(SignatureValidationConst.STATUS_PASS, StatusOf(report, SignatureValidationConst.CONDITION_INTEGRITY));
            Assert.Equal(SignatureValidationConst.CONCLUSION_UNKNOWN, report.Conclusion);
        }

        [Fact]
        public async Task ValidateAsync_ReadsEverySignatureAndKeepsEarlierOneIntactAfterLaterSigning()
        {
            using var pki = new TestPki();
            var pdf = SignedPdfFactory.SignWithTimestamp(pki, SignedPdfFactory.SignWithTimestamp(pki, SamplePdf()));
            var validator = CreateValidator(pki);

            var all = await validator.ValidateAsync(pdf, true, false, CancellationToken.None);
            var last = await validator.ValidateAsync(pdf, true, true, CancellationToken.None);

            Assert.Equal(2, all.Count);
            Assert.All(all, report => Assert.Equal(SignatureValidationConst.CONCLUSION_VALID, report.Conclusion));
            Assert.Single(last);
            Assert.Equal(1, last[0].Index);
        }

        [Fact]
        public async Task ValidateAsync_ReturnsEmptyListForFileWithoutSignature()
        {
            using var pki = new TestPki();

            Assert.Empty(await CreateValidator(pki).ValidateAsync(SamplePdf(), true, false, CancellationToken.None));
        }

        [Fact]
        public void ReadOrganization_PrefersFirstOrganizationalUnitThenOrganization()
        {
            using var rsa = System.Security.Cryptography.RSA.Create(2048);
            System.Security.Cryptography.X509Certificates.X509Certificate2 Create(string subject) => new System.Security.Cryptography.X509Certificates.CertificateRequest(subject, rsa,
                System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.RSASignaturePadding.Pkcs1).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));

            Assert.Equal("Trường A", CertificateNameReader.ReadOrganization(Create("CN=Người ký, OU=Phòng C, OU=Trường A, O=Bộ B, C=VN")));
            Assert.Equal("Bộ B", CertificateNameReader.ReadOrganization(Create("CN=Người ký, O=Bộ B, C=VN")));
            Assert.Null(CertificateNameReader.ReadOrganization(Create("CN=Người ký")));
        }
    }
}
