using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.shared.Utils;
using SigningBatchFile = kho.be.domain.Module.DigitalSignature.Entities.SigningBatchFile;

namespace kho.be.applications.Module.DigitalSignature.Dtos.SigningBatch
{
    // Trạng thái trong bộ nhớ của một lô đang ký và file đi qua các chặng chuẩn bị → ký → hoàn tất
    public record SigningPreparedFile(SigningBatchFile File, PdfPreparedSignatureDto Prepared, long HeldBytes);
}
