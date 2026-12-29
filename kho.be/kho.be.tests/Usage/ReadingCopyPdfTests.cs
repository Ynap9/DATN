using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.infrastructure.external.DigitalSignature.Base;
using kho.be.infrastructure.external.DigitalSignature.Implements;
using kho.be.infrastructure.external.Usage.Implements;
using kho.be.shared.Constants.DigitalSignature;
using Microsoft.Extensions.Logging.Abstractions;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace kho.be.tests.Usage
{
    // Bản sao in tên lưu trữ ở lề dưới nên không còn mang chữ ký gốc (TT05 Đ40.2), chỉ giữ hình khối chữ ký
    public class ReadingCopyPdfTests
    {
        private readonly PdfSignerExternal _pdfSigner = new(NullLogger<PdfSignerExternal>.Instance);
        private readonly ReadingCopyPdfExternal _readingCopy = new(NullLogger<ReadingCopyPdfExternal>.Instance);

        [Fact]
        public void AddArchiveName_DropsOriginalSignatureKeepsItsBlock()
        {
            var signed = Sign(NewPdf(), isShow: true);
            Assert.True(_pdfSigner.HasSignature(signed));

            var copy = _readingCopy.AddArchiveName(signed, "Trung tâm Lưu trữ lịch sử");

            Assert.False(_pdfSigner.HasSignature(copy));
            Assert.Empty(PdfSignatureReader.ReadAll(copy));
            using var document = PdfReader.Open(new MemoryStream(copy), PdfDocumentOpenMode.Import);
            Assert.Null(document.Internals.Catalog.Elements.GetDictionary("/AcroForm"));
            var annotation = document.Pages[0].Elements.GetArray("/Annots")!.Elements.GetDictionary(0)!;
            Assert.Equal("/Stamp", annotation.Elements.GetName("/Subtype"));
            Assert.NotNull(annotation.Elements.GetDictionary("/AP"));
        }

        [Fact]
        public void AddArchiveName_CopyCanBeSignedOnce()
        {
            var copy = _readingCopy.AddArchiveName(Sign(Sign(NewPdf(), isShow: true), isShow: false), "Trung tâm Lưu trữ lịch sử");

            Assert.Single(PdfSignatureReader.ReadAll(Sign(copy, isShow: true)));
        }

        [Fact]
        public void AddArchiveName_KeepsUnsignedPdfReadable()
        {
            using var document = PdfReader.Open(new MemoryStream(_readingCopy.AddArchiveName(NewPdf(), "Trung tâm Lưu trữ lịch sử")), PdfDocumentOpenMode.Import);

            Assert.Equal(1, document.PageCount);
        }

        private static byte[] NewPdf()
        {
            using var document = new PdfDocument();
            document.AddPage();
            using var stream = new MemoryStream();
            document.Save(stream);
            return stream.ToArray();
        }

        private byte[] Sign(byte[] pdf, bool isShow)
        {
            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest("CN=Trung tâm Lưu trữ lịch sử", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            var options = new PdfSigningOptionsDto
            {
                IsShowDigitalSignature = isShow,
                DigitalSignatureColor = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_COLOR,
                DigitalSignatureFont = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT,
                DigitalSignatureFontSize = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT_SIZE,
                Positions = [new PdfSigningPositionDto { Kind = TemplatePositionConst.DIGITAL_SIGNATURE, PageNumber = 1, XRatio = 0.5, YRatio = 0.1, WidthRatio = 0.3, HeightRatio = 0.05 }],
            };
            return _pdfSigner.Prepare(pdf, _pdfSigner.CreateContext(certificate, [certificate], options), new DateTime(2026, 12, 28, 8, 0, 0)).Bytes;
        }
    }
}
