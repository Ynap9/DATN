using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.SignalR;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.SignalR;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Core.Implements
{
    // Ghi thông báo; NotificationService gọi trong scope riêng nên DbContext ở đây tách khỏi DbContext của nghiệp vụ
    public class NotificationWriter : BaseService
    {
        private readonly ISignalRExternal _signalRExternal;

        public NotificationWriter(KhoDbContext khoDbContext, IMapper mapper, ILogger<NotificationWriter> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISignalRExternal signalRExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _signalRExternal = signalRExternal;
        }

        // Mỗi người nhận một dòng rồi đẩy NotificationCreated kèm số chưa đọc; chỉ dòng của quản trị mang BackgroundTaskId
        public async Task WriteAsync(NotifyRequestDto dto)
        {
            var adminUserIds = GetAdminUserIds();
            var recipientUserIds = dto.UserIds
                .Concat(dto.IncludeAdmins ? adminUserIds : [])
                .Where(userId => !dto.ExcludeActor || userId != dto.ActorUserId)
                .Distinct()
                .ToList();
            if (recipientUserIds.Count == 0)
            {
                return;
            }
            var actorName = dto.ActorUserId != null
                ? _khoDbContext.Users.Where(u => u.Id == dto.ActorUserId).Select(u => u.FullName).FirstOrDefault()
                : null;
            var (title, body) = NotificationTextBuilder.Build(dto.Type, new NotificationTextDto
            {
                SubjectName = dto.SubjectName,
                ActorName = actorName,
                ErrorMessage = dto.ErrorMessage,
                Title = dto.Title,
                Body = dto.Body,
            });
            var now = GetVietnamTime();
            var notifications = recipientUserIds
                .Select(userId => new UserNotification
                {
                    UserId = userId,
                    Type = dto.Type,
                    Title = title,
                    Body = body,
                    RefType = dto.RefType,
                    RefId = dto.RefId,
                    BackgroundTaskId = adminUserIds.Contains(userId) ? dto.BackgroundTaskId : null,
                    PayloadJson = dto.PayloadJson,
                    GroupCount = 1,
                    CreatedDate = now,
                }).ToList();
            _khoDbContext.UserNotifications.AddRange(notifications);
            _khoDbContext.SaveChanges();

            foreach (var notification in notifications)
            {
                var unreadCount = _khoDbContext.UserNotifications.Count(n => n.UserId == notification.UserId && !n.IsRead);
                await _signalRExternal.SendToUserAsync(notification.UserId, SignalRConst.EVENT_NOTIFICATION_CREATED, new ViewNotificationCreatedDto
                {
                    Id = notification.Id,
                    Type = notification.Type,
                    Title = notification.Title,
                    Body = notification.Body,
                    RefType = notification.RefType,
                    RefId = notification.RefId,
                    BackgroundTaskId = notification.BackgroundTaskId,
                    CreatedDate = notification.CreatedDate,
                    UnreadCount = unreadCount,
                });
            }
        }

        // Người dùng chưa xoá đang có vai trò SuperAdmin hoặc Quản trị kho
        private HashSet<string> GetAdminUserIds()
        {
            return (from ur in _khoDbContext.UserRoles
                    join r in _khoDbContext.Roles on ur.RoleId equals r.Id
                    join u in _khoDbContext.Users on ur.UserId equals u.Id
                    where !u.Deleted && (r.Name == RoleConstants.ROLE_SUPER_ADMIN || r.Name == RoleConstants.ROLE_KHO_ADMIN)
                    select ur.UserId).Distinct().ToHashSet();
        }
    }
}
