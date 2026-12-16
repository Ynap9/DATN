using kho.be.applications.Base.Dtos.DigitalSignature;

namespace kho.be.applications.Base.Interfaces.External.DigitalSignature
{
    public interface ISignatureValidatorExternal
    {
        Task<List<SignatureReportDto>> ValidateAsync(byte[] pdf, bool online, bool lastOnly, CancellationToken cancellationToken);
    }
}
