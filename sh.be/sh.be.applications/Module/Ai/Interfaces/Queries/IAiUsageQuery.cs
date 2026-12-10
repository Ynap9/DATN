using sh.be.applications.Module.Ai.Dtos.AiUsage;
using sh.be.applications.Module.Ai.Dtos.ProjectAiBudget;

namespace sh.be.applications.Module.Ai.Interfaces.Queries
{
    public interface IAiUsageQuery
    {
        Task<ProjectAiUsageDto> FindProjectUsage(int projectId);
        Task<AiTokenUsageDto> FindTokenUsage(DateTime fromDate, DateTime toDateExclusive);
    }
}
