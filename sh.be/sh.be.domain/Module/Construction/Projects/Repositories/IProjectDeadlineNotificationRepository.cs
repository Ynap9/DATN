using sh.be.domain.Module.Construction.Projects.Entities;

namespace sh.be.domain.Module.Construction.Projects.Repositories
{
    public interface IProjectDeadlineNotificationRepository
    {
        Task<HashSet<string>> GetClosedMailKeysAsync(IReadOnlyCollection<int> projectIds, DateTime today);
        void Add(ProjectDeadlineNotification notification);
    }
}
