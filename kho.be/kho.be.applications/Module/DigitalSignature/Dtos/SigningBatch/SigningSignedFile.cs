using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.shared.Utils;
using SigningBatchFile = kho.be.domain.Module.DigitalSignature.Entities.SigningBatchFile;

namespace kho.be.applications.Module.DigitalSignature.Dtos.SigningBatch
{
    public record SigningSignedFile(SigningBatchFile File, PdfPreparedSignatureDto Prepared, byte[] Signature, long HeldBytes);
}
