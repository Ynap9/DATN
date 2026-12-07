using Microsoft.EntityFrameworkCore;
using sh.be.applications.Module.Ai.Dtos.ProjectAiBudget;
using sh.be.applications.Module.Ai.Interfaces.Queries;
using sh.be.infrastructure.data.Persistence.Db;

namespace sh.be.infrastructure.data.Module.Ai.Queries
{
    public class AiUsageQuery : IAiUsageQuery
    {
        private readonly ShDbContext _shDbContext;

        public AiUsageQuery(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        // Số liệu cộng dồn từ sổ token của dự án; chưa có lượt nào thì mọi số bằng 0
        public async Task<ProjectAiUsageDto> FindProjectUsage(int projectId)
        {
            return await _shDbContext.AiUsageLogs
                .Where(l => l.ProjectId == projectId)
                .GroupBy(l => l.ProjectId)
                .Select(g => new ProjectAiUsageDto
                {
                    UsedTokens = g.Sum(l => (long)l.InputTokens + l.OutputTokens),
                    ReadCount = g.Count(),
                    FailedCount = g.Count(l => !l.IsSuccess),
                    TokenReadCount = g.Count(l => l.InputTokens + l.OutputTokens > 0),
                })
                .FirstOrDefaultAsync() ?? new ProjectAiUsageDto();
        }
    }
}
