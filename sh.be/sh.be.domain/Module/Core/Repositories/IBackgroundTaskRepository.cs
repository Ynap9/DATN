using sh.be.domain.Module.Core.Entities;

namespace sh.be.domain.Module.Core.Repositories
{
    public interface IBackgroundTaskRepository
    {
        Task<BackgroundTask?> FindByIdAsync(int id);
        Task ReloadAsync(BackgroundTask backgroundTask);
        Task<bool> TrySucceedRunningAsync(int id, string? resultJson, DateTime finishedDate);
        Task<int?> FindIdByRequestAsync(string createdByUserId, Guid requestId);
        Task<int?> FindIdByExclusiveKeyAsync(string exclusiveKey);
        Task<bool> TryAddAsync(BackgroundTask backgroundTask);
        Task<List<BackgroundTask>> GetRunningWithoutHeartbeatSinceAsync(DateTime heartbeatBefore);
        Task<List<BackgroundTask>> GetWaitingCreatedBeforeAsync(DateTime createdBefore);
        Task<int> DeleteFinishedBeforeAsync(DateTime finishedBefore);
    }
}
