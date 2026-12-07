using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Ai.Budgets.Entities;
using sh.be.domain.Module.Ai.Budgets.Repositories;
using sh.be.infrastructure.data.Persistence.Db;

namespace sh.be.infrastructure.data.Module.Ai.Repositories
{
    public class ProjectAiBudgetRepository : IProjectAiBudgetRepository
    {
        private readonly ShDbContext _shDbContext;

        public ProjectAiBudgetRepository(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        // Hạn mức token của dự án (mỗi dự án tối đa một dòng)
        public Task<ProjectAiBudget?> FindByProjectAsync(int projectId)
        {
            return _shDbContext.ProjectAiBudgets.FirstOrDefaultAsync(b => b.ProjectId == projectId);
        }

        public void Add(ProjectAiBudget budget)
        {
            _shDbContext.ProjectAiBudgets.Add(budget);
        }
    }
}
