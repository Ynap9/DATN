using kho.be.applications.Module.DigitalSignature.Dtos.Tool;

namespace kho.be.applications.Module.DigitalSignature.Interfaces
{
    public interface ISignatureToolService
    {
        Task<VerifySignatureResultDto> Verify(VerifySignatureDto dto, CancellationToken cancellationToken);
        Task<DiagnosticDto> Diagnose(CancellationToken cancellationToken);
    }
}
