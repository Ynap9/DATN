using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.infrastructure.data.Persistence.Db;

namespace sh.be.infrastructure.data.Module.Construction.Repositories
{
    public class ProjectDeadlineNotificationRepository : IProjectDeadlineNotificationRepository
    {
        private readonly ShDbContext _shDbContext;

        public ProjectDeadlineNotificationRepository(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        // Khoá của mail không gửi nữa trong lượt này
        public async Task<HashSet<string>> GetClosedMailKeysAsync(IReadOnlyCollection<int> projectIds, DateTime today)
        {
            var notifications = await _shDbContext.ProjectDeadlineNotifications
                .AsNoTracking()
                .Where(n => projectIds.Contains(n.ProjectId))
                .Select(n => new { n.ProjectId, n.NotificationType, n.EndedAt, n.ToAddress, n.IsSuccess, n.CreatedDate })
                .ToListAsync();
            return notifications
                .GroupBy(n => ProjectDomainService.BuildDeadlineSentKey(n.ProjectId, n.NotificationType, n.EndedAt, n.ToAddress))
                .Where(g => ProjectDomainService.IsDeadlineMailClosed(g.Any(n => n.IsSuccess), g.Count(), g.Max(n => n.CreatedDate), today))
                .Select(g => g.Key)
                .ToHashSet();
        }

        public void Add(ProjectDeadlineNotification notification)
        {
            _shDbContext.ProjectDeadlineNotifications.Add(notification);
        }
    }
}
