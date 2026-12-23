using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.infrastructure.external.DigitalSignature.Implements;
using kho.be.shared.Constants.DigitalSignature;
using Microsoft.Extensions.Logging.Abstractions;
using PdfSharp.Pdf;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;

namespace kho.be.tests.DigitalSignature
{
    // Chữ ký số của bản sao có xác thực hiện bằng chữ "BẢN SAO" (TT05 Đ41.2), không đè lên khối chữ ký của bản gốc
    public class CopySignatureTests
    {
        private readonly PdfSignerExternal _pdfSigner = new(NullLogger<PdfSignerExternal>.Instance);

        [Fact]
        public void Prepare_CopySignatureSitsBelowArchiveSignature()
        {
            var archive = SignatureRect(isCopy: false, TemplateConst.ARCHIVE_SIGNATURE_X_RATIO, TemplateConst.ARCHIVE_SIGNATURE_Y_RATIO,
                TemplateConst.ARCHIVE_SIGNATURE_WIDTH_RATIO, TemplateConst.ARCHIVE_SIGNATURE_HEIGHT_RATIO);
            var copy = SignatureRect(isCopy: true, TemplateConst.COPY_SIGNATURE_X_RATIO, TemplateConst.COPY_SIGNATURE_Y_RATIO,
                TemplateConst.COPY_SIGNATURE_WIDTH_RATIO, TemplateConst.COPY_SIGNATURE_HEIGHT_RATIO);

            Assert.True(copy.Top <= archive.Bottom + 0.5, $"Chữ BẢN SAO đè khối chữ ký gốc: {copy} / {archive}");
            Assert.Equal(archive.Right, copy.Right, 0.5);
        }

        [Fact]
        public void Prepare_CopySignatureHasOneShortLine()
        {
            var name = SignatureRect(isCopy: false, 0.5, 0.1, 0.3, 0.05);
            var copy = SignatureRect(isCopy: true, 0.5, 0.1, 0.3, 0.05);

            Assert.True(copy.Top - copy.Bottom < (name.Top - name.Bottom) * 0.7);
            Assert.True(copy.Right - copy.Left < name.Right - name.Left);
        }

        private (double Left, double Bottom, double Right, double Top) SignatureRect(bool isCopy, double x, double y, double width, double height)
        {
            using var document = new PdfDocument();
            var page = document.AddPage();
            page.Width = PdfSharp.Drawing.XUnitPt.FromPoint(PdfSigningConst.REFERENCE_PAGE_WIDTH);
            page.Height = PdfSharp.Drawing.XUnitPt.FromPoint(PdfSigningConst.REFERENCE_PAGE_HEIGHT);
            using var stream = new MemoryStream();
            document.Save(stream);

            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest("CN=Trung tâm Lưu trữ lịch sử", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            var options = new PdfSigningOptionsDto
            {
                IsCopy = isCopy,
                IsShowDigitalSignature = true,
                DigitalSignatureColor = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_COLOR,
                DigitalSignatureFont = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT,
                DigitalSignatureFontSize = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT_SIZE,
                Positions = [new PdfSigningPositionDto { Kind = TemplatePositionConst.DIGITAL_SIGNATURE, PageNumber = 1, XRatio = x, YRatio = y, WidthRatio = width, HeightRatio = height }],
            };
            var prepared = _pdfSigner.Prepare(stream.ToArray(), _pdfSigner.CreateContext(certificate, [certificate], options), new DateTime(2026, 12, 23, 8, 0, 0));
            var match = Regex.Match(Encoding.Latin1.GetString(prepared.Bytes), @"/Rect\s*\[\s*([\d.]+)\s+([\d.]+)\s+([\d.]+)\s+([\d.]+)\s*\]");
            Assert.True(match.Success);
            var numbers = Enumerable.Range(1, 4).Select(i => double.Parse(match.Groups[i].Value, CultureInfo.InvariantCulture)).ToList();
            return (numbers[0], numbers[1], numbers[2], numbers[3]);
        }
    }
}
