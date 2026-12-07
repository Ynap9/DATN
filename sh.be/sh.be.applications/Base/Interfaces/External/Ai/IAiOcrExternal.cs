using sh.be.applications.Base.Dtos.Ai;

namespace sh.be.applications.Base.Interfaces.External.Ai
{
    public interface IAiOcrExternal
    {
        Task<AiOcrExtractResultDto> ExtractAsync(AiOcrExtractRequestDto request, CancellationToken cancellationToken);
        Task CheckHealthAsync(CancellationToken cancellationToken);
    }
}
