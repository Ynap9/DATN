using sh.be.domain.Module.Ai.ProjectConfigs.Entities;

namespace sh.be.domain.Module.Ai.ProjectConfigs.Repositories
{
    public interface IProjectAiConfigRepository
    {
        Task<ProjectAiConfig?> FindByProjectAndDocumentTypeAsync(int projectId, int documentTypeId);
        void Add(ProjectAiConfig config);
    }
}
