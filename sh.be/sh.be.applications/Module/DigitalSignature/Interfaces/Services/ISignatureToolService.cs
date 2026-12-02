using sh.be.applications.Module.DigitalSignature.Dtos.Tool;

namespace sh.be.applications.Module.DigitalSignature.Interfaces.Services
{
    public interface ISignatureToolService
    {
        Task<VerifySignatureResultDto> Verify(VerifySignatureDto dto, CancellationToken cancellationToken);
        Task<DiagnosticDto> Diagnose(CancellationToken cancellationToken);
    }
}
