using sh.be.applications.Module.Ai.Dtos.ProjectAiBudget;

namespace sh.be.applications.Module.Ai.Interfaces.Services
{
    public interface IProjectAiBudgetService
    {
        Task<ViewProjectAiBudgetDto> FindByProject(int projectId);
        Task Save(int projectId, SaveProjectAiBudgetDto dto);
    }
}
