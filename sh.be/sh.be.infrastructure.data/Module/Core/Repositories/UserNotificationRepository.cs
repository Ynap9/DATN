using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Repositories;
using sh.be.infrastructure.data.Module.Core.Queries;
using sh.be.infrastructure.data.Persistence.Db;

namespace sh.be.infrastructure.data.Module.Core.Repositories
{
    public class UserNotificationRepository : IUserNotificationRepository
    {
        private readonly ShDbContext _shDbContext;

        public UserNotificationRepository(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        // Thêm thông báo (lưu qua unit of work)
        public void Add(UserNotification notification)
        {
            _shDbContext.UserNotifications.Add(notification);
        }

        // Thông báo theo id (tracked); tin dự án Lưu trữ của người không phải Admin coi như không tồn tại
        public Task<UserNotification?> FindByIdAsync(int id)
        {
            return _shDbContext.UserNotifications.Where(n => n.Id == id).VisibleToReceiver(_shDbContext).FirstOrDefaultAsync();
        }

        // Dòng chưa đọc mới nhất cùng người + Type + cặp tạo sau mốc, để gom tin (tracked)
        public Task<UserNotification?> FindGroupableAsync(string userId, string type, int? projectId, int? documentTypeId, DateTime createdAfter)
        {
            return _shDbContext.UserNotifications
                .Where(n => n.UserId == userId && n.Type == type && n.ProjectId == projectId && n.DocumentTypeId == documentTypeId
                    && !n.IsRead && n.CreatedDate >= createdAfter)
                .OrderByDescending(n => n.CreatedDate)
                .FirstOrDefaultAsync();
        }

        // Id dự án đã có thông báo Type này tạo sau mốc, để job không phát lại khi chạy lại
        public Task<List<int>> GetNotifiedProjectIdsAsync(string type, DateTime createdAfter)
        {
            return _shDbContext.UserNotifications
                .AsNoTracking()
                .Where(n => n.Type == type && n.ProjectId != null && n.CreatedDate >= createdAfter)
                .Select(n => n.ProjectId!.Value)
                .Distinct()
                .ToListAsync();
        }

        // Số thông báo chưa đọc của người dùng; khớp luật ẩn tin dự án Lưu trữ của danh sách
        public Task<int> CountUnreadAsync(string userId)
        {
            return _shDbContext.UserNotifications.Where(n => n.UserId == userId && !n.IsRead).VisibleToReceiver(_shDbContext).CountAsync();
        }

        // Đánh dấu đã đọc mọi dòng chưa đọc của người dùng, trả số dòng đã đổi
        public Task<int> MarkAllReadAsync(string userId, DateTime readDate)
        {
            return _shDbContext.UserNotifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true).SetProperty(n => n.ReadDate, readDate));
        }

        // Xoá cứng thông báo tạo trước mốc (đã đọc hay chưa), trả số dòng đã xoá
        public Task<int> DeleteCreatedBeforeAsync(DateTime createdBefore)
        {
            return _shDbContext.UserNotifications.Where(n => n.CreatedDate < createdBefore).ExecuteDeleteAsync();
        }
    }
}
