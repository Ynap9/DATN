using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.SignalR;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Queries;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.SignalR;
using sh.be.shared.HttpRequest.BaseRequest;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Core.Implements
{
    public class NotificationService : BaseService, INotificationService
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly IUserNotificationRepository _userNotificationRepository;
        private readonly INotificationQuery _notificationQuery;
        private readonly ISignalRExternal _signalRExternal;

        public NotificationService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<NotificationService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IServiceScopeFactory serviceScopeFactory, IUserNotificationRepository userNotificationRepository, INotificationQuery notificationQuery, ISignalRExternal signalRExternal
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _serviceScopeFactory = serviceScopeFactory;
            _userNotificationRepository = userNotificationRepository;
            _notificationQuery = notificationQuery;
            _signalRExternal = signalRExternal;
        }

        // Ghi thông báo trong scope riêng (DbContext / transaction riêng): lỗi ghi không để lại thay đổi dở trên DbContext của nghiệp vụ, chỉ ghi log
        public async Task NotifyAsync(NotifyRequestDto dto)
        {
            _logger.LogInformation($"{nameof(NotifyAsync)}, type={dto.Type}, projectId={dto.ProjectId}, documentTypeId={dto.DocumentTypeId}, backgroundTaskId={dto.BackgroundTaskId}");
            try
            {
                await using var scope = _serviceScopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<NotificationWriter>().WriteAsync(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(NotifyAsync)}, type={dto.Type}, projectId={dto.ProjectId}, documentTypeId={dto.DocumentTypeId}");
            }
        }

        // Thông báo của người đang đăng nhập
        public async Task<BaseResponsePagingDto<ViewNotificationDto>> FindMyPaging(FindPagingMyNotificationDto dto)
        {
            _logger.LogInformation($"{nameof(FindMyPaging)}, dto={JsonSerializer.Serialize(dto)}");
            return await _notificationQuery.FindMyPaging(dto, getCurrentUserId());
        }

        // Số thông báo chưa đọc của người đang đăng nhập
        public async Task<int> CountMyUnread()
        {
            return await _userNotificationRepository.CountUnreadAsync(getCurrentUserId());
        }

        // Đánh dấu một thông báo của mình đã đọc, đồng bộ số chưa đọc tới các tab khác; trả số chưa đọc còn lại
        public async Task<int> MarkRead(int id)
        {
            _logger.LogInformation($"{nameof(MarkRead)}, id={id}");
            var notification = await FindMyNotificationAsync(id);
            notification.MarkRead(GetVietnamTime());
            await _unitOfWork.SaveChangesAsync();
            return await SendUnreadCountAsync(notification.UserId);
        }

        // Đánh dấu mọi thông báo của mình đã đọc, đồng bộ số chưa đọc tới các tab khác; trả số chưa đọc còn lại
        public async Task<int> MarkAllRead()
        {
            var currentUserId = getCurrentUserId();
            var updatedCount = await _userNotificationRepository.MarkAllReadAsync(currentUserId, GetVietnamTime());
            _logger.LogInformation($"{nameof(MarkAllRead)}, updatedCount={updatedCount}");
            return await SendUnreadCountAsync(currentUserId);
        }

        // Văn bản của một thông báo QA trả lại hoặc phiếu chấm mẫu trượt (của mình), đọc lại chi tiết từ lượt QA
        public async Task<List<ViewReturnedSubmissionDto>> FindReturnedSubmissions(int id)
        {
            _logger.LogInformation($"{nameof(FindReturnedSubmissions)}, id={id}");
            var notification = await FindMyNotificationAsync(id);
            var hasReturnedSubmissions = notification.Type == NotificationConst.TYPE_QA_RETURNED || notification.Type == NotificationConst.TYPE_QA_SAMPLE_CONCLUDED;
            if (!hasReturnedSubmissions || notification.PayloadJson == null)
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorNotificationNotFound);
            }
            var payload = JsonSerializer.Deserialize<NotificationPayloadDto>(notification.PayloadJson)!;
            return await _notificationQuery.FindReturnedSubmissions(payload.SubmissionIds);
        }

        // Thông báo theo id của người đang đăng nhập; dòng của người khác coi như không tồn tại
        private async Task<UserNotification> FindMyNotificationAsync(int id)
        {
            var notification = await _userNotificationRepository.FindByIdAsync(id);
            if (notification == null || notification.UserId != getCurrentUserId())
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorNotificationNotFound);
            }
            return notification;
        }

        // Đẩy NotificationRead kèm số chưa đọc tới mọi kết nối của người dùng
        private async Task<int> SendUnreadCountAsync(string userId)
        {
            var unreadCount = await _userNotificationRepository.CountUnreadAsync(userId);
            await _signalRExternal.SendToUserAsync(userId, SignalRConst.EVENT_NOTIFICATION_READ, new ViewNotificationReadDto { UnreadCount = unreadCount });
            return unreadCount;
        }
    }
}
