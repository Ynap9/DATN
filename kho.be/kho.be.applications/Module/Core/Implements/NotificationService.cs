using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.SignalR;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.SignalR;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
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

        // Ghi bằng DbContext của scope riêng: lỗi ghi không để lại thay đổi dở trên DbContext của nghiệp vụ, chỉ ghi log.
        // Chỉ dòng của quản trị mang BackgroundTaskId
        public async Task NotifyAsync(NotifyRequestDto dto)
        {
            _logger.LogInformation($"{nameof(NotifyAsync)} type={dto.Type}, refType={dto.RefType}, refId={dto.RefId}, backgroundTaskId={dto.BackgroundTaskId}");
            try
            {
                await using var scope = _serviceScopeFactory.CreateAsyncScope();
                var khoDbContext = scope.ServiceProvider.GetRequiredService<KhoDbContext>();
                var adminUserIds = (from ur in khoDbContext.UserRoles
                                    join r in khoDbContext.Roles on ur.RoleId equals r.Id
                                    join u in khoDbContext.Users on ur.UserId equals u.Id
                                    where !u.Deleted && (r.Name == RoleConstants.ROLE_SUPER_ADMIN || r.Name == RoleConstants.ROLE_KHO_ADMIN)
                                    select ur.UserId).Distinct().ToHashSet();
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
                    ? khoDbContext.Users.Where(u => u.Id == dto.ActorUserId).Select(u => u.FullName).FirstOrDefault()
                    : null;
                var actorSentence = actorName != null ? String.Format(NotificationConst.BODY_ACTOR_FORMAT, actorName) : null;
                // Type chưa có mẫu thì dùng Title / Body nơi phát tự đặt
                    var (rawTitle, sentences) = dto.Type switch
                    {
                        NotificationConst.TYPE_BACKGROUND_TASK_DONE => (NotificationConst.TITLE_BACKGROUND_TASK_DONE,
                            new[] { dto.SubjectName, actorSentence }),
                        NotificationConst.TYPE_BACKGROUND_TASK_FAILED => (NotificationConst.TITLE_BACKGROUND_TASK_FAILED,
                            new[] { dto.SubjectName, dto.ErrorMessage, actorSentence }),
                        NotificationConst.TYPE_ARCHIVE_DUPLICATE_PENDING => (NotificationConst.TITLE_ARCHIVE_DUPLICATE_PENDING,
                            new[] { String.Format(NotificationConst.BODY_ARCHIVE_DUPLICATE_PENDING_FORMAT, dto.SubjectName) }),
                        NotificationConst.TYPE_ARCHIVE_DISPOSAL_REVIEW => (NotificationConst.TITLE_ARCHIVE_DISPOSAL_REVIEW,
                            new[] { String.Format(NotificationConst.BODY_ARCHIVE_DISPOSAL_REVIEW_FORMAT, dto.SubjectName), actorSentence }),
                        NotificationConst.TYPE_ARCHIVE_AIP_FAILED => (NotificationConst.TITLE_ARCHIVE_AIP_FAILED,
                            new[] { String.Format(NotificationConst.BODY_ARCHIVE_AIP_FAILED_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_HOLIDAY_GENERATED => (NotificationConst.TITLE_HOLIDAY_GENERATED,
                            new[] { dto.SubjectName, NotificationConst.BODY_HOLIDAY_GENERATED }),
                        NotificationConst.TYPE_INTEGRITY_CHECK_ERRORS => (NotificationConst.TITLE_INTEGRITY_CHECK_ERRORS, new[] { dto.Body }),
                        NotificationConst.TYPE_BACKUP_NOT_PASSED => (NotificationConst.TITLE_BACKUP_NOT_PASSED, new[] { dto.Body }),
                        NotificationConst.TYPE_BACKUP_FAILED => (NotificationConst.TITLE_BACKUP_FAILED, new[] { dto.Body }),
                        NotificationConst.TYPE_SIGNATURE_CHECK_WARNING => (NotificationConst.TITLE_SIGNATURE_CHECK_WARNING, new[] { dto.Body }),
                        NotificationConst.TYPE_SEARCH_QUEUE_BLOCKED => (NotificationConst.TITLE_SEARCH_QUEUE_BLOCKED, new[] { dto.Body }),
                        NotificationConst.TYPE_PUBLISH_REQUEST_CREATED => (NotificationConst.TITLE_PUBLISH_REQUEST_CREATED, new[] { dto.Body }),
                        NotificationConst.TYPE_PUBLISH_REQUEST_DECIDED => (NotificationConst.TITLE_PUBLISH_REQUEST_DECIDED, new[] { dto.Body }),
                        // SubjectName: mã đăng ký; ErrorMessage: tên cơ quan (khi gửi) hoặc ghi chú / lý do của kho
                        NotificationConst.TYPE_SUBMISSION_REGISTRATION_SUBMITTED => (NotificationConst.TITLE_SUBMISSION_REGISTRATION_SUBMITTED,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_REGISTRATION_SUBMITTED_FORMAT, dto.SubjectName, dto.ErrorMessage) }),
                        NotificationConst.TYPE_SUBMISSION_REGISTRATION_RETURNED => (NotificationConst.TITLE_SUBMISSION_REGISTRATION_RETURNED,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_REGISTRATION_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_SUBMISSION_REGISTRATION_AGREED => (NotificationConst.TITLE_SUBMISSION_REGISTRATION_AGREED,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_REGISTRATION_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_SUBMISSION_REGISTRATION_REJECTED => (NotificationConst.TITLE_SUBMISSION_REGISTRATION_REJECTED,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_REGISTRATION_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        // SubjectName: mã đăng ký; ErrorMessage: kết quả kiểm (số gói hợp lệ / lỗi, đối chiếu mục lục)
                        NotificationConst.TYPE_SUBMISSION_PACKAGE_CHECKED => (NotificationConst.TITLE_SUBMISSION_PACKAGE_CHECKED,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_REGISTRATION_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        // SubjectName: mã đăng ký; ErrorMessage: tên cơ quan nộp
                        NotificationConst.TYPE_SUBMISSION_READY_TO_RECEIVE => (NotificationConst.TITLE_SUBMISSION_READY_TO_RECEIVE,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_READY_TO_RECEIVE_FORMAT, dto.SubjectName, dto.ErrorMessage) }),
                        // SubjectName: mã đăng ký
                        NotificationConst.TYPE_SUBMISSION_RECEIVED => (NotificationConst.TITLE_SUBMISSION_RECEIVED,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_RECEIVED_FORMAT, dto.SubjectName) }),
                        // SubjectName: mã đăng ký; ErrorMessage: tên cơ quan nộp
                        NotificationConst.TYPE_SUBMISSION_SUBMITTED_FOR_APPROVAL => (NotificationConst.TITLE_SUBMISSION_SUBMITTED_FOR_APPROVAL,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_SUBMITTED_FOR_APPROVAL_FORMAT, dto.SubjectName, dto.ErrorMessage) }),
                        // SubjectName: mã đăng ký; ErrorMessage: số hồ sơ vào kho / không đạt
                        NotificationConst.TYPE_SUBMISSION_APPROVED => (NotificationConst.TITLE_SUBMISSION_APPROVED,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_APPROVED_FORMAT, dto.SubjectName, dto.ErrorMessage) }),
                        // SubjectName: mã đăng ký; ErrorMessage: lý do trả về
                        NotificationConst.TYPE_SUBMISSION_SENT_BACK => (NotificationConst.TITLE_SUBMISSION_SENT_BACK,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_SENT_BACK_FORMAT, dto.SubjectName, dto.ErrorMessage) }),
                        // SubjectName: mã đăng ký; ErrorMessage: cơ quan nộp, quyết định, số hồ sơ vào kho / không đạt
                        NotificationConst.TYPE_SUBMISSION_REPORTED => (NotificationConst.TITLE_SUBMISSION_REPORTED,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_REPORTED_FORMAT, dto.SubjectName, dto.ErrorMessage) }),
                        // SubjectName: tên cơ quan; ErrorMessage: năm tài liệu, hạn, trạng thái hạn
                        NotificationConst.TYPE_SUBMISSION_DUE_REMINDED => (NotificationConst.TITLE_SUBMISSION_DUE_REMINDED,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_DUE_REMINDED_FORMAT, dto.SubjectName, dto.ErrorMessage) }),
                        // SubjectName: số cơ quan; ErrorMessage: tên các cơ quan
                        NotificationConst.TYPE_SUBMISSION_DUE_SUMMARY => (NotificationConst.TITLE_SUBMISSION_DUE_SUMMARY,
                            new[] { String.Format(NotificationConst.BODY_SUBMISSION_DUE_SUMMARY_FORMAT, dto.SubjectName, dto.ErrorMessage) }),
                        NotificationConst.TYPE_DISPOSAL_LIST_SCANNED => (NotificationConst.TITLE_DISPOSAL_LIST_SCANNED, new[] { dto.Body }),
                        NotificationConst.TYPE_DISPOSAL_PROPOSAL_SUBMITTED => (NotificationConst.TITLE_DISPOSAL_PROPOSAL_SUBMITTED, new[] { dto.Body }),
                        // SubjectName: họ tên độc giả; ErrorMessage: hạn duyệt
                        NotificationConst.TYPE_READER_REGISTERED => (NotificationConst.TITLE_READER_REGISTERED,
                            new[] { String.Format(NotificationConst.BODY_READER_REGISTERED_FORMAT, dto.SubjectName, dto.ErrorMessage) }),
                        // SubjectName: mã phiếu; ErrorMessage: trạng thái / kết quả / lý do
                        NotificationConst.TYPE_USAGE_REQUEST_SUBMITTED => (NotificationConst.TITLE_USAGE_REQUEST_SUBMITTED,
                            new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_USAGE_REQUEST_STATE_SUBMITTED => (NotificationConst.TITLE_USAGE_REQUEST_STATE_SUBMITTED,
                            new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_USAGE_REQUEST_STATE_REVIEWED => (NotificationConst.TITLE_USAGE_REQUEST_STATE_REVIEWED,
                            new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_USAGE_REQUEST_BATCH_SUBMITTED => (NotificationConst.TITLE_USAGE_REQUEST_BATCH_SUBMITTED,
                            new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_USAGE_REQUEST_BATCH_RETURNED => (NotificationConst.TITLE_USAGE_REQUEST_BATCH_RETURNED,
                            new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_USAGE_REQUEST_STATUS => (NotificationConst.TITLE_USAGE_REQUEST_STATUS,
                            new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_USAGE_REQUEST_RESULT => (NotificationConst.TITLE_USAGE_REQUEST_RESULT,
                            new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_USAGE_COPY_READY => (NotificationConst.TITLE_USAGE_COPY_READY,
                            new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_USAGE_INFO_SUBMITTED => (NotificationConst.TITLE_USAGE_INFO_SUBMITTED,
                            new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_USAGE_INFO_RESULT_SUBMITTED => (NotificationConst.TITLE_USAGE_INFO_RESULT_SUBMITTED,
                            new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        NotificationConst.TYPE_USAGE_INFO_RESULT_RETURNED => (NotificationConst.TITLE_USAGE_INFO_RESULT_RETURNED,
                            new[] { String.Format(NotificationConst.BODY_USAGE_REQUEST_FORMAT, dto.SubjectName), dto.ErrorMessage }),
                        // SubjectName: loại việc, mã và hạn
                        NotificationConst.TYPE_TRACKING_DUE => (NotificationConst.TITLE_TRACKING_DUE, new[] { dto.SubjectName }),
                        NotificationConst.TYPE_TRACKING_OVERDUE => (NotificationConst.TITLE_TRACKING_OVERDUE, new[] { dto.SubjectName }),
                        _ => (dto.Title ?? dto.Type, new[] { dto.Body }),
                    };
                var title = StringUtils.Truncate(rawTitle, NotificationConst.TITLE_MAX_LENGTH);
                var body = StringUtils.Truncate(String.Join(NotificationConst.SENTENCE_SEPARATOR, sentences.Where(s => !String.IsNullOrWhiteSpace(s))),
                    NotificationConst.BODY_MAX_LENGTH);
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
                khoDbContext.UserNotifications.AddRange(notifications);
                khoDbContext.SaveChanges();

                foreach (var notification in notifications)
                {
                    var unreadCount = khoDbContext.UserNotifications.Count(n => n.UserId == notification.UserId && !n.IsRead);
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
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(NotifyAsync)} type={dto.Type}, refType={dto.RefType}, refId={dto.RefId}");
            }
        }

        public PagingResult<ViewNotificationDto> FindMyPaging(FindPagingMyNotificationDto dto)
        {
            _logger.LogInformation($"{nameof(FindMyPaging)} dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var types = dto.Types ?? [];
            // Lấy trọn ngày cuối, màn chỉ gửi ngày không có giờ
            var toDate = dto.ToDate?.Date.AddDays(1);
            var query = from n in _khoDbContext.UserNotifications
                        where n.UserId == currentUserId
                            && (dto.IsRead == null || n.IsRead == dto.IsRead)
                            && (string.IsNullOrEmpty(dto.Type) || n.Type == dto.Type)
                            && (types.Count == 0 || types.Contains(n.Type))
                            && (string.IsNullOrEmpty(dto.RefType) || n.RefType == dto.RefType)
                            && (string.IsNullOrEmpty(dto.RefId) || n.RefId == dto.RefId)
                            && (dto.FromDate == null || n.CreatedDate >= dto.FromDate)
                            && (toDate == null || n.CreatedDate < toDate)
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
