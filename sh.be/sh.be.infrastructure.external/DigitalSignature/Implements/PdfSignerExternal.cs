using Microsoft.Extensions.Logging;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.applications.Base.Interfaces.External.DigitalSignature;
using sh.be.infrastructure.external.DigitalSignature.Base;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace sh.be.infrastructure.external.DigitalSignature.Implements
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
            var signerName = certificate.GetNameInfo(X509NameType.SimpleName, false);
            return new PdfSigningContextDto
            {
                Certificate = certificate,
                Chain = chain,
                SignerName = signerName,
                // Tài liệu lưu trữ ký thay cơ quan có thẩm quyền: hiện tên cơ quan nếu chứng thư có, không thì tên người ký
                DisplayName = options.IsArchive ? CertificateNameReader.ReadOrganization(certificate) ?? signerName : signerName,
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
        public PdfPreparedSignatureDto Prepare(byte[] pdf, PdfSigningContextDto context, DateTime signedAt)
        {
            var prepared = _pdfPreparer.Prepare(pdf, context, signedAt);
            return new PdfPreparedSignatureDto
            {
                Bytes = prepared.Bytes,
                ContentsHexStart = prepared.ContentsHexStart,
                ContentsHexLength = prepared.ContentsHexLength,
                SignedAttributes = CmsBuilder.BuildSignedAttributes(prepared.SignedContentHash, context.SigningCertificateV2),
                SignedAt = signedAt,
            };
        }

        // Nối bản /DSS chứa dữ liệu kiểm tra dài hạn vào file đã ký để lên PAdES B-LT
        public byte[] AppendDss(byte[] signedPdf, DssEvidenceDto evidence)
        {
            return _pdfPreparer.AppendDss(signedPdf, evidence);
        }

        public byte[] Complete(PdfPreparedSignatureDto prepared, byte[] signature, byte[] timestampToken, PdfSigningContextDto context)
        {
            var cms = CmsBuilder.Assemble(prepared.SignedAttributes, signature, context.Certificate, context.Chain, timestampToken);
            var hex = Convert.ToHexString(cms);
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
