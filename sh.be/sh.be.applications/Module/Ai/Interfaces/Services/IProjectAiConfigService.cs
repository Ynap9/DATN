using sh.be.applications.Module.Ai.Dtos.ProjectAiConfig;

namespace sh.be.applications.Module.Ai.Interfaces.Services
{
    public interface IProjectAiConfigService
    {
        Task<ViewProjectAiConfigDto?> FindByPair(int projectId, int documentTypeId);
        Task<int> Save(int projectId, int documentTypeId, SaveProjectAiConfigDto dto);
        Task Delete(int projectId, int documentTypeId);
    }
}
