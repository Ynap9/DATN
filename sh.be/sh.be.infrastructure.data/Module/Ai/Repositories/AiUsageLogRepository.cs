using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Ai.Budgets.Entities;
using sh.be.domain.Module.Ai.Budgets.Repositories;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Ai;

namespace sh.be.infrastructure.data.Module.Ai.Repositories
{
    public class AiUsageLogRepository : IAiUsageLogRepository
    {
        private readonly ShDbContext _shDbContext;

        public AiUsageLogRepository(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        // Tổng token vào + ra đã dùng của dự án, cộng dồn từ trước tới nay
        public Task<long> SumTokensByProjectAsync(int projectId)
        {
            return _shDbContext.AiUsageLogs.Where(l => l.ProjectId == projectId).SumAsync(l => (long)l.InputTokens + l.OutputTokens);
        }

        // Token trung bình mỗi lượt đọc thành công của cặp dự án · loại văn bản; chưa có lượt nào thì null
        public async Task<long?> GetAverageSuccessTokensAsync(int projectId, int documentTypeId)
        {
            return (long?)await _shDbContext.AiUsageLogs
                .Where(l => l.ProjectId == projectId && l.DocumentTypeId == documentTypeId && l.IsSuccess && l.InputTokens + l.OutputTokens > 0)
                .AverageAsync(l => (double?)((long)l.InputTokens + l.OutputTokens));
        }

        // Văn bản lượt đọc hàng loạt đã xử lý từ thời điểm tác vụ tạo: thành công, hoặc lỗi không phải loại cần đọc lại
        public async Task<HashSet<int>> GetBatchHandledSubmissionIdsAsync(int projectId, DateTime fromDate, IReadOnlyList<string> retryErrorCodes)
        {
            var submissionIds = await _shDbContext.AiUsageLogs
                .Where(l => l.ProjectId == projectId && l.Source == AiUsageConst.SOURCE_BATCH && l.CreatedDate >= fromDate
                    && (l.IsSuccess || l.ErrorCode == null || !retryErrorCodes.Contains(l.ErrorCode)))
                .Select(l => l.SubmissionId)
                .Distinct()
                .ToListAsync();
            return submissionIds.ToHashSet();
        }

        public void Add(AiUsageLog usageLog)
        {
            _shDbContext.AiUsageLogs.Add(usageLog);
        }
    }
}
