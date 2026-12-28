using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.BackgroundJob;
using kho.be.applications.Base.Interfaces.External.SignalR;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Core.Dtos.BackgroundTask;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Core.Jobs;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.SignalR;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Core.Implements
{
    public class BackgroundTaskService : BaseService, IBackgroundTaskService
    {
        private readonly IBackgroundJobExternal _backgroundJobExternal;
        private readonly IServiceProvider _serviceProvider;
        private readonly ISignalRExternal _signalRExternal;
        private readonly INotificationService _notificationService;
        private readonly IPermissionService _permissionService;

        public BackgroundTaskService(KhoDbContext khoDbContext, IMapper mapper, ILogger<BackgroundTaskService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IBackgroundJobExternal backgroundJobExternal, IServiceProvider serviceProvider, ISignalRExternal signalRExternal,
            INotificationService notificationService, IPermissionService permissionService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _backgroundJobExternal = backgroundJobExternal;
            _serviceProvider = serviceProvider;
            _signalRExternal = signalRExternal;
            _notificationService = notificationService;
            _permissionService = permissionService;
        }

        // Tạo tác vụ nền rồi đưa vào queue của Kind; gửi lại cùng requestId trả tác vụ cũ, khoá độc quyền đang có người giữ thì 212
        public int Enqueue(string kind, string? refType, string? refId, Guid requestId, object parameters, string? exclusiveKey, string? createdByUserId = null)
        {
            // Job định kỳ không có người đăng nhập thì truyền AuditLogConstants.SYSTEM_USER
            var currentUserId = createdByUserId ?? getCurrentUserId();
            _logger.LogInformation($"{nameof(Enqueue)} kind={kind}, refType={refType}, refId={refId}, requestId={requestId}, exclusiveKey={exclusiveKey}, userId={currentUserId}");
            var queue = _serviceProvider.GetRequiredKeyedService<IBackgroundTaskHandler>(kind).Queue;
            if (!_backgroundJobExternal.HasServerForQueue(queue))
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundJobUnavailable);
            }
            var backgroundTask = new BackgroundTask
            {
                Kind = kind,
                Status = BackgroundTaskConst.STATUS_WAITING,
                RefType = refType,
                RefId = refId,
                CreatedByUserId = currentUserId,
                RequestId = requestId,
                MaxAttempts = BackgroundTaskConst.MAX_ATTEMPTS,
                ParametersJson = JsonSerializer.Serialize(parameters),
                ExclusiveKey = exclusiveKey,
                CreatedDate = GetVietnamTime(),
            };
            _khoDbContext.BackgroundTasks.Add(backgroundTask);
            try
            {
                _khoDbContext.SaveChanges();
            }
            // Trùng requestId hoặc khoá độc quyền (kể cả hai request chạy song song) do unique index chặn
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: ExternalErrorCodes.SqlUniqueIndexViolation or ExternalErrorCodes.SqlUniqueConstraintViolation })
            {
                _khoDbContext.Entry(backgroundTask).State = EntityState.Detached;
                var existingTaskId = _khoDbContext.BackgroundTasks
                    .Where(t => t.CreatedByUserId == currentUserId && t.RequestId == requestId)
                    .Select(t => (int?)t.Id)
                    .FirstOrDefault();
                if (existingTaskId != null)
                {
                    return existingTaskId.Value;
                }
                var runningTaskId = exclusiveKey != null
                    ? _khoDbContext.BackgroundTasks.Where(t => t.ExclusiveKey == exclusiveKey).Select(t => (int?)t.Id).FirstOrDefault()
                    : null;
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundTaskRunning,
                    runningTaskId != null ? String.Format(BackgroundTaskConst.RUNNING_MESSAGE_FORMAT, runningTaskId) : null);
            }
            // Không đưa được vào Hangfire thì chốt Lỗi ngay để nhả khoá độc quyền, không bắt đối tượng chờ watchdog
            try
            {
                backgroundTask.HangfireJobId = _backgroundJobExternal.Enqueue<BackgroundTaskJob>(job => job.ExecuteAsync(backgroundTask.Id), queue,
                    new Dictionary<string, string>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Enqueue)} taskId={backgroundTask.Id}");
                Fail(backgroundTask, ErrorMessages.GetMessage(ErrorCodes.CoreErrorBackgroundJobUnavailable), ex.ToString(), GetVietnamTime());
                _khoDbContext.SaveChanges();
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundJobUnavailable);
            }
            _khoDbContext.SaveChanges();
            return backgroundTask.Id;
        }

        // Chốt Thành công ngay trong transaction ghi dữ liệu của handler (gọi trước Commit): dữ liệu và trạng thái cùng lưu hoặc cùng bỏ.
        // Tác vụ đã bị chốt trước đó (watchdog chuyển Lỗi) thì ném lỗi để handler Rollback, không ghi dữ liệu của tác vụ đã đóng
        public void SucceedInTransaction(int backgroundTaskId, object? result)
        {
            _logger.LogInformation($"{nameof(SucceedInTransaction)} taskId={backgroundTaskId}");
            var resultJson = result != null ? JsonSerializer.Serialize(result) : null;
            var finishedDate = GetVietnamTime();
            var updatedCount = _khoDbContext.BackgroundTasks
                .Where(t => t.Id == backgroundTaskId && t.Status == BackgroundTaskConst.STATUS_RUNNING)
                .ExecuteUpdate(s => s
                    .SetProperty(t => t.Status, BackgroundTaskConst.STATUS_SUCCEEDED)
                    .SetProperty(t => t.Progress, BackgroundTaskConst.PROGRESS_DONE)
                    .SetProperty(t => t.ResultJson, resultJson)
                    .SetProperty(t => t.ErrorMessage, (string?)null)
                    .SetProperty(t => t.ErrorDetail, (string?)null)
                    .SetProperty(t => t.ExclusiveKey, (string?)null)
                    .SetProperty(t => t.FinishedDate, finishedDate)
                    .SetProperty(t => t.HeartbeatDate, finishedDate));
            if (updatedCount == 0)
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundTaskClosed);
            }
        }

        // Danh sách tác vụ: quản trị xem hết, người khác chỉ tác vụ mình tạo
        public PagingResult<ViewBackgroundTaskDto> FindPaging(FindPagingBackgroundTaskDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var scopeUserId = GetScopeUserId();
            // Lấy trọn ngày cuối, màn chỉ gửi ngày không có giờ
            var toDate = dto.ToDate?.Date.AddDays(1);
            var query = from t in _khoDbContext.BackgroundTasks
                        join u in _khoDbContext.Users on t.CreatedByUserId equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        where (scopeUserId == null || t.CreatedByUserId == scopeUserId)
                            && (string.IsNullOrEmpty(dto.Kind) || t.Kind == dto.Kind)
                            && (dto.Status == null || t.Status == dto.Status)
                            && (string.IsNullOrEmpty(dto.RefType) || t.RefType == dto.RefType)
                            && (string.IsNullOrEmpty(dto.RefId) || t.RefId == dto.RefId)
                            && (dto.FromDate == null || t.CreatedDate >= dto.FromDate)
                            && (toDate == null || t.CreatedDate < toDate)
                        orderby t.CreatedDate descending, t.Id descending
                        select new ViewBackgroundTaskDto
                        {
                            Id = t.Id,
                            Kind = t.Kind,
                            Status = t.Status,
                            RefType = t.RefType,
                            RefId = t.RefId,
                            CreatedByUserId = t.CreatedByUserId,
                            CreatedByFullName = u != null ? u.FullName : null,
                            Attempt = t.Attempt,
                            MaxAttempts = t.MaxAttempts,
                            Progress = t.Progress,
                            ProgressText = t.ProgressText,
                            ErrorMessage = t.ErrorMessage,
                            CreatedDate = t.CreatedDate,
                            StartedDate = t.StartedDate,
                            FinishedDate = t.FinishedDate,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            foreach (var item in items)
            {
                item.Title = BuildTitle(item.Kind);
            }
            return new PagingResult<ViewBackgroundTaskDto> { Items = items, TotalItems = total };
        }

        // Chi tiết tác vụ trong phạm vi xem như danh sách; ngoài phạm vi báo không tồn tại; ErrorDetail chỉ trả cho quản trị
        public FindBackgroundTaskByIdDto FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            var scopeUserId = GetScopeUserId();
            var backgroundTask = (from t in _khoDbContext.BackgroundTasks
                                  join u in _khoDbContext.Users on t.CreatedByUserId equals u.Id into users
                                  from u in users.DefaultIfEmpty()
                                  where t.Id == id && (scopeUserId == null || t.CreatedByUserId == scopeUserId)
                                  select new FindBackgroundTaskByIdDto
                                  {
                                      Id = t.Id,
                                      Kind = t.Kind,
                                      Status = t.Status,
                                      RefType = t.RefType,
                                      RefId = t.RefId,
                                      CreatedByUserId = t.CreatedByUserId,
                                      CreatedByFullName = u != null ? u.FullName : null,
                                      Attempt = t.Attempt,
                                      MaxAttempts = t.MaxAttempts,
                                      Progress = t.Progress,
                                      ProgressText = t.ProgressText,
                                      ErrorMessage = t.ErrorMessage,
                                      CreatedDate = t.CreatedDate,
                                      StartedDate = t.StartedDate,
                                      FinishedDate = t.FinishedDate,
                                      ParametersJson = t.ParametersJson,
                                      ResultJson = t.ResultJson,
                                      HangfireJobId = t.HangfireJobId,
                                      ErrorDetail = scopeUserId == null ? t.ErrorDetail : null,
                                      HeartbeatDate = t.HeartbeatDate,
                                  }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundTaskNotFound);
            backgroundTask.Title = BuildTitle(backgroundTask.Kind);
            return backgroundTask;
        }

        public int CreateDevDelay(CreateDevDelayBackgroundTaskDto dto)
        {
            var parameters = new DevDelayParametersDto
            {
                Seconds = dto.Seconds,
                FailTimes = dto.FailTimes,
            };
            return Enqueue(BackgroundTaskConst.KIND_DEV_DELAY, dto.RefType, dto.RefId, dto.RequestId, parameters, dto.ExclusiveKey);
        }

        // Người nhận BackgroundTaskUpdated: người tạo và mọi quản trị (SignalR bỏ qua người không online)
        public List<string> GetUpdatedRecipientUserIds(BackgroundTask backgroundTask)
        {
            var recipientUserIds = (from ur in _khoDbContext.UserRoles
                                    join r in _khoDbContext.Roles on ur.RoleId equals r.Id
                                    where r.Name == RoleConstants.ROLE_SUPER_ADMIN || r.Name == RoleConstants.ROLE_KHO_ADMIN
                                    select ur.UserId).Distinct().ToList();
            recipientUserIds.Add(backgroundTask.CreatedByUserId);
            return recipientUserIds.Distinct().ToList();
        }

        // Đẩy BackgroundTaskUpdated theo trạng thái đã lưu của tác vụ; lỗi đẩy SignalR chỉ ghi log, không làm hỏng tác vụ
        public async Task SendUpdatedAsync(BackgroundTask backgroundTask, IReadOnlyCollection<string> recipientUserIds)
        {
            var payload = new ViewBackgroundTaskUpdatedDto
            {
                Id = backgroundTask.Id,
                Kind = backgroundTask.Kind,
                Status = backgroundTask.Status,
                Progress = backgroundTask.Progress,
                ProgressText = backgroundTask.ProgressText,
                RefType = backgroundTask.RefType,
                RefId = backgroundTask.RefId,
            };
            try
            {
                foreach (var userId in recipientUserIds)
                {
                    await _signalRExternal.SendToUserAsync(userId, SignalRConst.EVENT_BACKGROUND_TASK_UPDATED, payload);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(SendUpdatedAsync)} taskId={backgroundTask.Id}");
            }
        }

        // Tác vụ đã chốt: báo handler (lỗi chỉ ghi log, không làm hỏng tác vụ), rồi báo người tạo theo Type của handler;
        // lỗi (hoặc thành công khi handler khai) thì mọi quản trị nhận thêm dòng có BackgroundTaskId
        public async Task NotifyFinishedAsync(BackgroundTask backgroundTask, IBackgroundTaskHandler handler)
        {
            try
            {
                await handler.OnFinishedAsync(backgroundTask);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(NotifyFinishedAsync)} taskId={backgroundTask.Id}");
            }

            var isSucceeded = backgroundTask.Status == BackgroundTaskConst.STATUS_SUCCEEDED;
            // Tác vụ do job tạo (người tạo "system") không có ai nhận thông báo người tạo, lỗi vẫn báo quản trị
            var isSystem = backgroundTask.CreatedByUserId == AuditLogConstants.SYSTEM_USER;
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = isSucceeded ? handler.SucceededNotificationType : handler.FailedNotificationType,
                RefType = backgroundTask.RefType,
                RefId = backgroundTask.RefId,
                BackgroundTaskId = backgroundTask.Id,
                UserIds = isSystem ? [] : [backgroundTask.CreatedByUserId],
                IncludeAdmins = !isSucceeded || handler.NotifiesAdminsOnSuccess,
                ActorUserId = isSystem ? null : backgroundTask.CreatedByUserId,
                SubjectName = $"{BuildTitle(backgroundTask.Kind)} #{backgroundTask.Id}",
                ErrorMessage = backgroundTask.ErrorMessage,
            });
        }

        // Bắt đầu một lượt chạy; ngày bắt đầu giữ từ lượt đầu
        public void Start(BackgroundTask backgroundTask, DateTime startedDate)
        {
            backgroundTask.Status = BackgroundTaskConst.STATUS_RUNNING;
            backgroundTask.StartedDate ??= startedDate;
            backgroundTask.HeartbeatDate = startedDate;
        }

        public void ReportProgress(BackgroundTask backgroundTask, int percent, string? text, DateTime reportedDate)
        {
            backgroundTask.Progress = Math.Clamp(percent, 0, BackgroundTaskConst.PROGRESS_DONE);
            backgroundTask.ProgressText = text?.Length > BackgroundTaskConst.PROGRESS_TEXT_MAX_LENGTH ? text[..BackgroundTaskConst.PROGRESS_TEXT_MAX_LENGTH] : text;
            backgroundTask.HeartbeatDate = reportedDate;
        }

        // Lỗi tạm thời: chờ chạy lại theo mốc của lần thử thứ Attempt, vẫn giữ khoá độc quyền để đối tượng không bị tác vụ khác chen vào
        public TimeSpan ScheduleRetry(BackgroundTask backgroundTask, string errorDetail)
        {
            backgroundTask.Attempt++;
            backgroundTask.Status = BackgroundTaskConst.STATUS_RETRYING;
            backgroundTask.ErrorDetail = errorDetail;
            var delayIndex = Math.Min(backgroundTask.Attempt, BackgroundTaskConst.RETRY_DELAY_SECONDS.Length) - 1;
            return TimeSpan.FromSeconds(BackgroundTaskConst.RETRY_DELAY_SECONDS[delayIndex]);
        }

        public void Succeed(BackgroundTask backgroundTask, string? resultJson, DateTime finishedDate)
        {
            backgroundTask.Status = BackgroundTaskConst.STATUS_SUCCEEDED;
            backgroundTask.Progress = BackgroundTaskConst.PROGRESS_DONE;
            backgroundTask.ResultJson = resultJson;
            backgroundTask.ErrorMessage = null;
            backgroundTask.ErrorDetail = null;
            backgroundTask.ExclusiveKey = null;
            backgroundTask.FinishedDate = finishedDate;
            backgroundTask.HeartbeatDate = finishedDate;
        }

        public void Fail(BackgroundTask backgroundTask, string errorMessage, string? errorDetail, DateTime finishedDate)
        {
            backgroundTask.Status = BackgroundTaskConst.STATUS_FAILED;
            backgroundTask.ErrorMessage = errorMessage.Length > BackgroundTaskConst.ERROR_MESSAGE_MAX_LENGTH
                ? errorMessage[..BackgroundTaskConst.ERROR_MESSAGE_MAX_LENGTH]
                : errorMessage;
            backgroundTask.ErrorDetail = errorDetail;
            backgroundTask.ExclusiveKey = null;
            backgroundTask.FinishedDate = finishedDate;
        }

        // Tiêu đề hiển thị theo Kind; Kind chưa khai tiêu đề thì hiện chính Kind
        public static string BuildTitle(string kind)
        {
            return kind switch
            {
                BackgroundTaskConst.KIND_DEV_DELAY => BackgroundTaskConst.TITLE_DEV_DELAY,
                BackgroundTaskConst.KIND_SIGNING_BATCH_ZIP => BackgroundTaskConst.TITLE_SIGNING_BATCH_ZIP,
                BackgroundTaskConst.KIND_SYSTEM_SIGNING_PREPARE => BackgroundTaskConst.TITLE_SYSTEM_SIGNING_PREPARE,
                BackgroundTaskConst.KIND_PACKAGE_VERIFY => BackgroundTaskConst.TITLE_PACKAGE_VERIFY,
                BackgroundTaskConst.KIND_PACKAGE_BUILD => BackgroundTaskConst.TITLE_PACKAGE_BUILD,
                BackgroundTaskConst.KIND_ARCHIVE_IMPORT => BackgroundTaskConst.TITLE_ARCHIVE_IMPORT,
                BackgroundTaskConst.KIND_ARCHIVE_AIP_BUILD => BackgroundTaskConst.TITLE_ARCHIVE_AIP_BUILD,
                BackgroundTaskConst.KIND_INTEGRITY_CHECK => BackgroundTaskConst.TITLE_INTEGRITY_CHECK,
                BackgroundTaskConst.KIND_SUBMISSION_PACKAGE_CHECK => BackgroundTaskConst.TITLE_SUBMISSION_PACKAGE_CHECK,
                BackgroundTaskConst.KIND_SUBMISSION_RETURN_ZIP => BackgroundTaskConst.TITLE_SUBMISSION_RETURN_ZIP,
                BackgroundTaskConst.KIND_SUBMISSION_PROCESS_ZIP => BackgroundTaskConst.TITLE_SUBMISSION_PROCESS_ZIP,
                BackgroundTaskConst.KIND_BACKUP_RUN => BackgroundTaskConst.TITLE_BACKUP_RUN,
                BackgroundTaskConst.KIND_BACKUP_RESTORE => BackgroundTaskConst.TITLE_BACKUP_RESTORE,
                BackgroundTaskConst.KIND_SIGNATURE_CHECK => BackgroundTaskConst.TITLE_SIGNATURE_CHECK,
                BackgroundTaskConst.KIND_DISPOSAL_EXECUTE => BackgroundTaskConst.TITLE_DISPOSAL_EXECUTE,
                BackgroundTaskConst.KIND_ARCHIVE_TIMESTAMP => BackgroundTaskConst.TITLE_ARCHIVE_TIMESTAMP,
                BackgroundTaskConst.KIND_SEARCH_REBUILD => BackgroundTaskConst.TITLE_SEARCH_REBUILD,
                _ => kind,
            };
        }

        // Quản trị trả null (không giới hạn), người khác trả userId để chỉ xem tác vụ mình tạo
        private string? GetScopeUserId()
        {
            var currentUserId = getCurrentUserId();
            return _permissionService.IsAdmin(currentUserId) ? null : currentUserId;
        }
    }
}
