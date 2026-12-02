using Microsoft.Extensions.Logging.Abstractions;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.infrastructure.external.DigitalSignature.Base;
using sh.be.infrastructure.external.DigitalSignature.Implements;
using sh.be.shared.Constants.DigitalSignature;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;

namespace sh.be.tests.DigitalSignature
{
    public class PdfPreparerTests
    {
        private readonly PdfSignerExternal _pdfSigner = new(NullLogger<PdfSignerExternal>.Instance);

        private PdfPreparedSignatureDto Prepare(byte[] pdf)
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest("CN=Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            var context = _pdfSigner.CreateContext(certificate, [certificate], new PdfSigningOptionsDto { DigitalSignatureColor = "#000000", DigitalSignatureFont = "Arial", DigitalSignatureFontSize = 10 });
            return _pdfSigner.Prepare(pdf, context, DateTime.Now);
        }

        public static IEnumerable<object[]> SamplePdfs()
        {
            yield return [TestPdfFactory.CreateWithXrefTable()];
            yield return [TestPdfFactory.CreateWithXrefStream()];
        }

        [Theory]
        [MemberData(nameof(SamplePdfs))]
        public void Prepare_AppendsRevisionWithByteRangeCoveringWholeFileExceptContents(byte[] pdf)
        {
            var prepared = Prepare(pdf);

            var text = Encoding.Latin1.GetString(prepared.Bytes);
            var match = Regex.Matches(text, PdfSigningConst.BYTE_RANGE_PATTERN).Last();
            var ranges = Enumerable.Range(1, 4).Select(i => long.Parse(match.Groups[i].Value, CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(0, ranges[0]);
            Assert.Equal(prepared.ContentsHexStart - 1, ranges[1]);
            Assert.Equal(prepared.ContentsHexStart + prepared.ContentsHexLength + 1, ranges[2]);
            Assert.Equal(prepared.Bytes.Length, ranges[2] + ranges[3]);
            Assert.Equal(pdf, prepared.Bytes[..pdf.Length]);
            Assert.All(text.Substring(prepared.ContentsHexStart, prepared.ContentsHexLength), character => Assert.Equal('0', character));
        }

        [Theory]
        [MemberData(nameof(SamplePdfs))]
        public void ReadAll_ReadsFilledSignatureThatCoversWholeFileAndVerifies(byte[] pdf)
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest("CN=Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            var context = _pdfSigner.CreateContext(certificate, [certificate], new PdfSigningOptionsDto { DigitalSignatureColor = "#000000", DigitalSignatureFont = "Arial", DigitalSignatureFontSize = 10 });
            var prepared = _pdfSigner.Prepare(pdf, context, DateTime.Now);
            var signature = rsa.SignData(prepared.SignedAttributes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var cms = CmsBuilder.Assemble(prepared.SignedAttributes, signature, certificate, [certificate], [0x05, 0x00]);
            Encoding.Latin1.GetBytes(Convert.ToHexString(cms)).CopyTo(prepared.Bytes, prepared.ContentsHexStart);

            var read = PdfSignatureReader.ReadAll(prepared.Bytes).Single();

            Assert.True(read.IsRangeValid);
            Assert.True(read.CoversWholeFile);
            var signedCms = new SignedCms(new ContentInfo(PdfSignatureReader.ReadSignedContent(prepared.Bytes, read)), true);
            signedCms.Decode(read.Cms);
            signedCms.CheckSignature(true);
        }

        [Fact]
        public void ReadAll_ReturnsEmptyWhenFileHasNoSignature()
        {
            Assert.Empty(PdfSignatureReader.ReadAll(TestPdfFactory.CreateWithXrefTable()));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(PdfSigningConst.SIGNATURE_SCAN_CHUNK_CHARS - 5)]
        [InlineData(PdfSigningConst.SIGNATURE_SCAN_CHUNK_CHARS * 2 + 100)]
        public void HasSignature_FindsMarkerAnywhereIncludingAcrossChunkBoundary(int markerAt)
        {
            var bytes = new byte[PdfSigningConst.SIGNATURE_SCAN_CHUNK_CHARS * 3];
            Array.Fill(bytes, (byte)' ');
            Encoding.Latin1.GetBytes("/Type /Sig ").CopyTo(bytes, markerAt);

            Assert.True(_pdfSigner.HasSignature(bytes));
        }

        [Fact]
        public void HasSignature_IgnoresSigFlagsKeyword()
        {
            var bytes = Encoding.Latin1.GetBytes("<< /AcroForm << /SigFlags 3 >> >>");

            Assert.False(_pdfSigner.HasSignature(bytes));
        }

        [Theory]
        [MemberData(nameof(SamplePdfs))]
        public void Prepare_ReturnsFileThatReloadsWithLargerObjectCountAndHasSignature(byte[] pdf)
        {
            var prepared = Prepare(pdf);

            Assert.False(_pdfSigner.HasSignature(pdf));
            Assert.True(_pdfSigner.HasSignature(prepared.Bytes));
            Assert.True(PdfRevisionReader.Load(prepared.Bytes).Size > PdfRevisionReader.Load(pdf).Size);
        }
    }
}
