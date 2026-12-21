using kho.be.applications.Base.Dtos.DigitalSignature;
using System.Security.Cryptography.X509Certificates;

namespace kho.be.applications.Base.Interfaces.External.DigitalSignature
{
    public interface IPdfSignerExternal
    {
        PdfSigningContextDto CreateContext(X509Certificate2 certificate, IReadOnlyList<X509Certificate2> chain, PdfSigningOptionsDto options);
        bool HasSignature(byte[] pdf);
        bool HasFont(string fontFamily);
        PdfPreparedSignatureDto Prepare(byte[] pdf, PdfSigningContextDto context, DateTime signedAt, DssEvidenceDto? evidence = null);
        byte[] Complete(PdfPreparedSignatureDto prepared, byte[] signature, byte[] timestampToken, PdfSigningContextDto context);
        byte[] AppendDss(byte[] signedPdf, DssEvidenceDto evidence);
        PdfPreparedSignatureDto PrepareDocumentTimestamp(byte[] pdf, DssEvidenceDto? evidence);
        byte[] CompleteDocumentTimestamp(PdfPreparedSignatureDto prepared, byte[] timestampToken);
    }
}
