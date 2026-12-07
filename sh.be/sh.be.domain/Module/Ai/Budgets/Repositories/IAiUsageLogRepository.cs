using sh.be.domain.Module.Ai.Budgets.Entities;

namespace sh.be.domain.Module.Ai.Budgets.Repositories
{
    public interface IAiUsageLogRepository
    {
        Task<long> SumTokensByProjectAsync(int projectId);
        Task<long?> GetAverageSuccessTokensAsync(int projectId, int documentTypeId);
        Task<HashSet<int>> GetBatchHandledSubmissionIdsAsync(int projectId, DateTime fromDate, IReadOnlyList<string> retryErrorCodes);
        void Add(AiUsageLog usageLog);
    }
}
