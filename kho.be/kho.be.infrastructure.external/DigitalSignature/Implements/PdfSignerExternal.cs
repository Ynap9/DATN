using Microsoft.Extensions.Logging;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.infrastructure.external.DigitalSignature.Base;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace kho.be.infrastructure.external.DigitalSignature.Implements
{
    public class PdfSignerExternal : IPdfSignerExternal
    {
        private readonly PdfPreparer _pdfPreparer;
        private readonly AppearanceFontResolver _fontResolver = new();

        public PdfSignerExternal(ILogger<PdfSignerExternal> logger)
        {
            _pdfPreparer = new(new PdfAppearanceBuilder(_fontResolver));
            if (!_fontResolver.HasFont(TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT))
            {
                logger.LogWarning(string.Format(PdfSigningConst.FONT_MISSING_WARNING, TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT));
            }
        }

        // Dựng ngữ cảnh ký với chuỗi chứng thư đã dựng từ CA ghim
        public PdfSigningContextDto CreateContext(X509Certificate2 certificate, IReadOnlyList<X509Certificate2> chain, PdfSigningOptionsDto options)
        {
            return new PdfSigningContextDto
            {
                Certificate = certificate,
                Chain = chain,
                // Tên hiện trên chữ ký là chủ chứng thư: chứng thư cá nhân ra tên người, chứng thư cơ quan ra tên cơ quan
                SignerName = certificate.GetNameInfo(X509NameType.SimpleName, false),
                SigningCertificateV2 = CmsBuilder.BuildSigningCertificateV2(certificate),
                Options = options,
            };
        }

        public bool HasFont(string fontFamily)
        {
            return _fontResolver.HasFont(fontFamily);
        }

        public bool HasSignature(byte[] pdf)
        {
            return PdfSignatureReader.HasSignature(pdf);
        }

        // Dựng bản nối chờ chữ ký và signedAttributes từ hash hai đoạn ByteRange
        public PdfPreparedSignatureDto Prepare(byte[] pdf, PdfSigningContextDto context, DateTime signedAt, DssEvidenceDto? evidence = null)
        {
            var prepared = _pdfPreparer.Prepare(pdf, context, signedAt, evidence);
            return new PdfPreparedSignatureDto
            {
                Bytes = prepared.Bytes,
                ContentsHexStart = prepared.ContentsHexStart,
                ContentsHexLength = prepared.ContentsHexLength,
                SignedAttributes = CmsBuilder.BuildSignedAttributes(prepared.SignedContentHash, context.SigningCertificateV2),
                SignedAt = signedAt,
                Evidence = evidence,
            };
        }

        // Nối bản /DSS chứa dữ liệu kiểm tra dài hạn vào file đã ký để lên PAdES B-LT
        public byte[] AppendDss(byte[] signedPdf, DssEvidenceDto evidence)
        {
            return _pdfPreparer.AppendDss(signedPdf, evidence);
        }

        public byte[] Complete(PdfPreparedSignatureDto prepared, byte[] signature, byte[] timestampToken, PdfSigningContextDto context)
        {
            return WriteContents(prepared, CmsBuilder.Assemble(prepared.SignedAttributes, signature, context.Certificate, context.Chain, timestampToken));
        }

        // Bản nối chờ dấu thời gian tài liệu; ContentHash là hash cần gửi máy TSA
        public PdfPreparedSignatureDto PrepareDocumentTimestamp(byte[] pdf, DssEvidenceDto? evidence)
        {
            var prepared = _pdfPreparer.PrepareDocumentTimestamp(pdf, evidence);
            return new PdfPreparedSignatureDto
            {
                Bytes = prepared.Bytes,
                ContentsHexStart = prepared.ContentsHexStart,
                ContentsHexLength = prepared.ContentsHexLength,
                ContentHash = prepared.SignedContentHash,
                Evidence = evidence,
            };
        }

        // Token RFC 3161 là cả nội dung /Contents của dấu thời gian tài liệu
        public byte[] CompleteDocumentTimestamp(PdfPreparedSignatureDto prepared, byte[] timestampToken)
        {
            return WriteContents(prepared, timestampToken);
        }

        private static byte[] WriteContents(PdfPreparedSignatureDto prepared, byte[] contents)
        {
            var hex = Convert.ToHexString(contents);
            if (hex.Length > prepared.ContentsHexLength)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSignatureTooLarge);
            }

            var output = prepared.Bytes.ToArray();
            Encoding.Latin1.GetBytes(hex).CopyTo(output, prepared.ContentsHexStart);
            return output;
        }
    }
}
