using Microsoft.Extensions.Logging.Abstractions;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.infrastructure.external.DigitalSignature.Base;
using sh.be.infrastructure.external.DigitalSignature.Implements;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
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
            yield return [TestPdfFactory.CreateWithIndirectForm()];
        }

        [Fact]
        public void Prepare_AddsSignatureFieldIntoIndirectAcroFormAndArrays()
        {
            var prepared = Prepare(TestPdfFactory.CreateWithIndirectForm());

            var revision = PdfRevisionReader.Load(prepared.Bytes);
            var field = Regex.Match(PdfRevisionReader.GetObjectBody(revision, 5)!, @"(\d+) 0 R").Groups[1].Value;
            Assert.Contains("/Sig", PdfRevisionReader.GetObjectBody(revision, int.Parse(field, CultureInfo.InvariantCulture)));
            Assert.Contains(field + " 0 R", PdfRevisionReader.GetObjectBody(revision, 6));
            Assert.Contains("/SigFlags 3", PdfRevisionReader.GetObjectBody(revision, 4));
            Assert.Contains("/AcroForm 4 0 R", PdfRevisionReader.GetObjectBody(revision, 1));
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

        private static PdfSigningOptionsDto ArchiveOptions(int pageNumber = TemplateConst.ARCHIVE_SIGNATURE_PAGE)
        {
            return new PdfSigningOptionsDto
            {
                IsArchive = true,
                IsShowDigitalSignature = true,
                DigitalSignatureColor = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_COLOR,
                DigitalSignatureFont = "Arial",
                DigitalSignatureFontSize = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT_SIZE,
                Positions =
                [
                    new PdfSigningPositionDto
                    {
                        Kind = TemplatePositionConst.DIGITAL_SIGNATURE,
                        PageNumber = pageNumber,
                        XRatio = TemplateConst.ARCHIVE_SIGNATURE_X_RATIO,
                        YRatio = TemplateConst.ARCHIVE_SIGNATURE_Y_RATIO,
                        WidthRatio = TemplateConst.ARCHIVE_SIGNATURE_WIDTH_RATIO,
                        HeightRatio = TemplateConst.ARCHIVE_SIGNATURE_HEIGHT_RATIO,
                    },
                ],
            };
        }

        [Theory]
        [InlineData("CN=Nguyen Van A, OU=Phong Luu tru, OU=Truong A, O=Bo B", true)]
        [InlineData("CN=Nguyen Van A, OU=Truong A, O=Bo B", false)]
        public void CreateContext_ShowsCertificateOwnerName(string subject, bool isArchive)
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest(subject, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));

            var context = _pdfSigner.CreateContext(certificate, [certificate], new PdfSigningOptionsDto { IsArchive = isArchive });

            Assert.Equal("Nguyen Van A", context.SignerName);
        }

        [Fact]
        public void Prepare_RejectsTemplatePageBeyondFileWithPageCountInMessage()
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest("CN=Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            var context = _pdfSigner.CreateContext(certificate, [certificate], ArchiveOptions(pageNumber: 3));

            var exception = Assert.Throws<UserFriendlyException>(() => _pdfSigner.Prepare(TestPdfFactory.CreateWithPages(1), context, DateTime.Now));

            Assert.Equal(ErrorCodes.DigitalSignatureErrorTemplatePageNotFound, exception.ErrorCode);
            Assert.Equal("Mẫu đặt ở trang 3, file có 1 trang", exception.Message);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(90)]
        [InlineData(180)]
        [InlineData(270)]
        public void Prepare_PlacesArchiveSignatureAtTopRightAsSeenOnRotatedPage(int rotate)
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest("CN=Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            var context = _pdfSigner.CreateContext(certificate, [certificate], ArchiveOptions());

            var prepared = _pdfSigner.Prepare(TestPdfFactory.CreateWithPages(1, rotate), context, DateTime.Now);

            var text = Encoding.Latin1.GetString(prepared.Bytes);
            var rect = Regex.Matches(text, @"/Rect\s*\[([^\]]+)\]").Last().Groups[1].Value
                .Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray();
            var (pageWidth, pageHeight) = (595d, 842d);
            var (shownWidth, shownHeight) = rotate is 90 or 270 ? (pageHeight, pageWidth) : (pageWidth, pageHeight);
            // Đổi khung về toạ độ người nhìn thấy: u từ mép trái, v từ mép trên của trang đã xoay
            var (left, right, top) = rotate switch
            {
                90 => (rect[1], rect[3], rect[0]),
                180 => (pageWidth - rect[2], pageWidth - rect[0], rect[1]),
                270 => (pageHeight - rect[3], pageHeight - rect[1], pageWidth - rect[2]),
                _ => (rect[0], rect[2], pageHeight - rect[3]),
            };

            Assert.Equal(shownWidth * (TemplateConst.ARCHIVE_SIGNATURE_X_RATIO + TemplateConst.ARCHIVE_SIGNATURE_WIDTH_RATIO), right, 0.5);
            Assert.Equal(shownHeight * TemplateConst.ARCHIVE_SIGNATURE_Y_RATIO, top, 0.5);
            Assert.True(left > shownWidth / 2);
            Assert.Equal(rotate != 0, text.Contains("/Matrix [", StringComparison.Ordinal));
        }

        [Fact]
        public void Prepare_PlacesArchiveSignatureInsideCropBox()
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest("CN=Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            var context = _pdfSigner.CreateContext(certificate, [certificate], ArchiveOptions());

            var prepared = _pdfSigner.Prepare(TestPdfFactory.CreateWithPages(1, cropBox: new PdfRectangle(new XPoint(100, 200), new XPoint(400, 700))), context, DateTime.Now);

            var rect = Regex.Matches(Encoding.Latin1.GetString(prepared.Bytes), @"/Rect\s*\[([^\]]+)\]").Last().Groups[1].Value
                .Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(100 + 300 * (TemplateConst.ARCHIVE_SIGNATURE_X_RATIO + TemplateConst.ARCHIVE_SIGNATURE_WIDTH_RATIO), rect[2], 0.5);
            Assert.Equal(700 - 500 * TemplateConst.ARCHIVE_SIGNATURE_Y_RATIO, rect[3], 0.5);
        }

        [Fact]
        public void Prepare_KeepsPdfAConditions()
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest("CN=Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            var context = _pdfSigner.CreateContext(certificate, [certificate], ArchiveOptions());

            var text = Encoding.Latin1.GetString(_pdfSigner.Prepare(TestPdfFactory.CreateWithCatalogEntries(), context, DateTime.Now).Bytes);

            Assert.Contains("/FontFile2", text);
            Assert.Matches(@"/Widget/P \d+ 0 R/F 4/", text);
            var catalog = Regex.Matches(text, @"/Type\s*/Catalog[^
]*").Last().Value;
            Assert.Contains("/OutputIntents", catalog);
            Assert.Contains("/Lang", catalog);
            Assert.Contains("/AcroForm", catalog);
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
