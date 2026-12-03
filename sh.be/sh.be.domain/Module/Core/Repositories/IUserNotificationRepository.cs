using sh.be.domain.Module.Core.Entities;

namespace sh.be.domain.Module.Core.Repositories
{
    public interface IUserNotificationRepository
    {
        void Add(UserNotification notification);
        Task<UserNotification?> FindByIdAsync(int id);
        Task<UserNotification?> FindGroupableAsync(string userId, string type, int? projectId, int? documentTypeId, DateTime createdAfter);
        Task<List<int>> GetNotifiedProjectIdsAsync(string type, DateTime createdAfter);
        Task<int> CountUnreadAsync(string userId);
        Task<int> MarkAllReadAsync(string userId, DateTime readDate);
        Task<int> DeleteCreatedBeforeAsync(DateTime createdBefore);
    }
}
