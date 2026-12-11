using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.SignalR;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.SignalR;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Core.Implements
{
    public class NotificationService : BaseService, INotificationService
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ISignalRExternal _signalRExternal;

        public NotificationService(KhoDbContext khoDbContext, IMapper mapper, ILogger<NotificationService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IServiceScopeFactory serviceScopeFactory, ISignalRExternal signalRExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _serviceScopeFactory = serviceScopeFactory;
            _signalRExternal = signalRExternal;
        }

        // Ghi thông báo trong scope riêng (DbContext riêng): lỗi ghi không để lại thay đổi dở trên DbContext của nghiệp vụ, chỉ ghi log
        public async Task NotifyAsync(NotifyRequestDto dto)
        {
            _logger.LogInformation($"{nameof(NotifyAsync)} type={dto.Type}, refType={dto.RefType}, refId={dto.RefId}, backgroundTaskId={dto.BackgroundTaskId}");
            try
            {
                await using var scope = _serviceScopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<NotificationWriter>().WriteAsync(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(NotifyAsync)} type={dto.Type}, refType={dto.RefType}, refId={dto.RefId}");
            }
        }

        // Thông báo của người đang đăng nhập, mới nhất trước
        public PagingResult<ViewNotificationDto> FindMyPaging(FindPagingMyNotificationDto dto)
        {
            _logger.LogInformation($"{nameof(FindMyPaging)} dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var types = dto.Types ?? [];
            var query = from n in _khoDbContext.UserNotifications
                        where n.UserId == currentUserId
                            && (dto.IsRead == null || n.IsRead == dto.IsRead)
                            && (string.IsNullOrEmpty(dto.Type) || n.Type == dto.Type)
                            && (types.Count == 0 || types.Contains(n.Type))
                            && (string.IsNullOrEmpty(dto.RefType) || n.RefType == dto.RefType)
                            && (string.IsNullOrEmpty(dto.RefId) || n.RefId == dto.RefId)
                            && (dto.FromDate == null || n.CreatedDate >= dto.FromDate)
                            && (dto.ToDate == null || n.CreatedDate <= dto.ToDate)
                            && (string.IsNullOrEmpty(dto.Keyword) || n.Title.Contains(dto.Keyword) || n.Body.Contains(dto.Keyword))
                        orderby n.CreatedDate descending, n.Id descending
                        select new ViewNotificationDto
                        {
                            Id = n.Id,
                            Type = n.Type,
                            Title = n.Title,
                            Body = n.Body,
                            RefType = n.RefType,
                            RefId = n.RefId,
                            BackgroundTaskId = n.BackgroundTaskId,
                            GroupCount = n.GroupCount,
                            IsRead = n.IsRead,
                            ReadDate = n.ReadDate,
                            CreatedDate = n.CreatedDate,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            return new PagingResult<ViewNotificationDto> { Items = items, TotalItems = total };
        }

        // Số thông báo chưa đọc của người đang đăng nhập
        public int CountMyUnread()
        {
            var currentUserId = getCurrentUserId();
            return _khoDbContext.UserNotifications.Count(n => n.UserId == currentUserId && !n.IsRead);
        }

        // Đánh dấu một thông báo của mình đã đọc, đồng bộ số chưa đọc tới các tab khác; trả số chưa đọc còn lại
        public async Task<int> MarkRead(int id)
        {
            _logger.LogInformation($"{nameof(MarkRead)} id={id}");
            var currentUserId = getCurrentUserId();
            // Dòng của người khác coi như không tồn tại
            var notification = _khoDbContext.UserNotifications.FirstOrDefault(n => n.Id == id && n.UserId == currentUserId)
                ?? throw new UserFriendlyException(ErrorCodes.CoreErrorNotificationNotFound);
            if (!notification.IsRead)
            {
                notification.IsRead = true;
                notification.ReadDate = GetVietnamTime();
                _khoDbContext.SaveChanges();
            }
            return await SendUnreadCountAsync(currentUserId);
        }

        // Đánh dấu mọi thông báo của mình đã đọc, đồng bộ số chưa đọc tới các tab khác; trả số chưa đọc còn lại
        public async Task<int> MarkAllRead()
        {
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var updatedCount = _khoDbContext.UserNotifications
                .Where(n => n.UserId == currentUserId && !n.IsRead)
                .ExecuteUpdate(s => s.SetProperty(n => n.IsRead, true).SetProperty(n => n.ReadDate, now));
            _logger.LogInformation($"{nameof(MarkAllRead)} updatedCount={updatedCount}");
            return await SendUnreadCountAsync(currentUserId);
        }

        // Đẩy NotificationRead kèm số chưa đọc tới mọi kết nối của người dùng
        private async Task<int> SendUnreadCountAsync(string userId)
        {
            var unreadCount = _khoDbContext.UserNotifications.Count(n => n.UserId == userId && !n.IsRead);
            await _signalRExternal.SendToUserAsync(userId, SignalRConst.EVENT_NOTIFICATION_READ, new ViewNotificationReadDto { UnreadCount = unreadCount });
            return unreadCount;
        }
    }
}
