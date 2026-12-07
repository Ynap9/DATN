using sh.be.domain.Module.Ai.Budgets.Entities;

namespace sh.be.domain.Module.Ai.Budgets.Repositories
{
    public interface IProjectAiBudgetRepository
    {
        Task<ProjectAiBudget?> FindByProjectAsync(int projectId);
        void Add(ProjectAiBudget budget);
    }
}
