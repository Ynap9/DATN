using sh.be.domain.Module.Core.Entities;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;

namespace sh.be.infrastructure.data.Module.Core.Queries
{
    public static class NotificationScopeExtension
    {
        // Dự án Lưu trữ chỉ Admin thấy: tin gắn dự án Lưu trữ bị ẩn với người nhận không phải Admin / SuperAdmin (cả danh sách lẫn số chưa đọc)
        public static IQueryable<UserNotification> VisibleToReceiver(this IQueryable<UserNotification> notifications, ShDbContext dbContext)
        {
            return notifications.Where(n => n.ProjectId == null
                || !dbContext.Projects.Any(p => p.Id == n.ProjectId && p.Status == ProjectConst.ARCHIVED)
                || dbContext.UserRoles.Any(ur => ur.UserId == n.UserId
                    && dbContext.Roles.Any(r => r.Id == ur.RoleId && (r.Name == RoleConstants.ROLE_ADMIN || r.Name == RoleConstants.ROLE_SUPER_ADMIN))));
        }
    }
}
