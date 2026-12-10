using Microsoft.EntityFrameworkCore;
using sh.be.applications.Module.Ai.Dtos.AiUsage;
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

        // Token đã tốn trên mọi dự án trong [fromDate, toDateExclusive), kể cả lượt lỗi; tổng cộng từ các dòng theo model.
        // Tên model / nhà cung cấp lấy cả bản đã xoá mềm để lượt cũ vẫn hiện đúng tên
        public async Task<AiTokenUsageDto> FindTokenUsage(DateTime fromDate, DateTime toDateExclusive)
        {
            var logs = _shDbContext.AiUsageLogs.AsNoTracking().Where(l => l.CreatedDate >= fromDate && l.CreatedDate < toDateExclusive);
            var days = await logs
                .GroupBy(l => l.CreatedDate.Date)
                .Select(g => new AiTokenDayDto
                {
                    Date = g.Key,
                    InputTokens = g.Sum(l => (long)l.InputTokens),
                    OutputTokens = g.Sum(l => (long)l.OutputTokens),
                    Calls = g.Sum(l => l.Calls),
                })
                .ToListAsync();
            var models = await logs
                .GroupBy(l => l.AiModelId)
                .Select(g => new AiTokenModelDto
                {
                    AiModelId = g.Key,
                    InputTokens = g.Sum(l => (long)l.InputTokens),
                    OutputTokens = g.Sum(l => (long)l.OutputTokens),
                    Calls = g.Sum(l => l.Calls),
                    ReadCount = g.Count(),
                })
                .ToListAsync();

            var modelIds = models.Select(m => m.AiModelId).ToList();
            var names = await (
                from model in _shDbContext.AiModels.IgnoreQueryFilters().AsNoTracking()
                join provider in _shDbContext.AiProviders.IgnoreQueryFilters().AsNoTracking() on model.ProviderId equals provider.Id into providers
                from provider in providers.DefaultIfEmpty()
                where modelIds.Contains(model.Id)
                select new { model.Id, model.DisplayName, ProviderName = provider != null ? provider.Name : null })
                .ToDictionaryAsync(n => n.Id);
            foreach (var model in models)
            {
                model.ModelName = names.GetValueOrDefault(model.AiModelId)?.DisplayName;
                model.ProviderName = names.GetValueOrDefault(model.AiModelId)?.ProviderName;
            }

            return new AiTokenUsageDto
            {
                InputTokens = models.Sum(m => m.InputTokens),
                OutputTokens = models.Sum(m => m.OutputTokens),
                Calls = models.Sum(m => m.Calls),
                ReadCount = models.Sum(m => m.ReadCount),
                Days = days,
                Models = models,
            };
        }
    }
}
