using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.BackgroundJob;
using sh.be.applications.Base.Interfaces.External.SignalR;
using sh.be.applications.Module.Core.Dtos.BackgroundTask;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.SignalR;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Core.Jobs
{
    // Job Hangfire chung của mọi tác vụ nền, tham số chỉ taskId. Job tự bắt mọi lỗi và ghi vào BackgroundTask nên Hangfire không tự thử lại.
    // Job cũng là IBackgroundTaskProgress của lần chạy: mỗi lần chạy một instance riêng (scope Hangfire) nên giữ được trạng thái lần chạy
    public class BackgroundTaskJob : BaseService, IBackgroundTaskProgress
    {
        private readonly IBackgroundTaskRepository _backgroundTaskRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly IBackgroundJobExternal _backgroundJobExternal;
        private readonly ISignalRExternal _signalRExternal;
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly INotificationService _notificationService;

        private BackgroundTask? _backgroundTask;
        private List<string> _recipientUserIds = [];
        private DateTime? _lastSavedDate;

        public BackgroundTaskJob(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<BackgroundTaskJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IBackgroundTaskRepository backgroundTaskRepository, IRoleRepository roleRepository, IProjectRepository projectRepository,
            IBackgroundJobExternal backgroundJobExternal, ISignalRExternal signalRExternal, IServiceScopeFactory serviceScopeFactory, INotificationService notificationService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _backgroundTaskRepository = backgroundTaskRepository;
            _roleRepository = roleRepository;
            _projectRepository = projectRepository;
            _backgroundJobExternal = backgroundJobExternal;
            _signalRExternal = signalRExternal;
            _serviceScopeFactory = serviceScopeFactory;
            _notificationService = notificationService;
        }

        // Chạy handler theo Kind rồi ghi kết quả; lỗi tạm thời còn lượt thì hẹn chạy lại, lỗi khác hoặc hết lượt thì chốt Lỗi
        public async Task ExecuteAsync(int taskId)
        {
            _logger.LogInformation($"{nameof(ExecuteAsync)}, taskId={taskId}");
            var backgroundTask = await _backgroundTaskRepository.FindByIdAsync(taskId);
            // Tác vụ đã bị dọn hoặc đã chốt (watchdog chuyển Lỗi) thì bỏ lần chạy này
            if (backgroundTask == null || backgroundTask.IsFinished())
            {
                return;
            }

            // Người nhận tiến độ: người tạo, Leader đang hoạt động của dự án, Admin (SignalR bỏ qua người không online)
            var recipientUserIds = await _roleRepository.GetAdminUserIdsAsync();
            recipientUserIds.Add(backgroundTask.CreatedByUserId);
            if (backgroundTask.ProjectId != null)
            {
                recipientUserIds.AddRange(await _projectRepository.GetActiveLeaderUserIdsAsync(backgroundTask.ProjectId.Value));
            }
            _recipientUserIds = recipientUserIds.Distinct().ToList();
            _backgroundTask = backgroundTask;

            backgroundTask.Start(GetVietnamTime());
            await SaveAndNotifyAsync();

            // Handler chạy trong scope riêng: lỗi giữa chừng không để lại thay đổi dở trên DbContext dùng để ghi trạng thái tác vụ
            await using var handlerScope = _serviceScopeFactory.CreateAsyncScope();
            IBackgroundTaskHandler? handler = null;
            try
            {
                handler = handlerScope.ServiceProvider.GetRequiredKeyedService<IBackgroundTaskHandler>(backgroundTask.Kind);
                await NotifyRunningChangedAsync(handler, true);
                var result = await handler.ExecuteAsync(backgroundTask, this);
                // Handler đã chốt Thành công trong transaction của nó (DbContext khác): đọc lại để không ghi đè, bỏ tiến độ chưa lưu
                if (handler.SucceedsInOwnTransaction)
                {
                    await _backgroundTaskRepository.ReloadAsync(backgroundTask);
                }
                else
                {
                    backgroundTask.Succeed(result != null ? JsonSerializer.Serialize(result) : null, GetVietnamTime());
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(ExecuteAsync)}, taskId={taskId}, kind={backgroundTask.Kind}, attempt={backgroundTask.Attempt}");
                var isTransient = TransientErrorCodes.IsTransient(ex);
                if (handler != null && isTransient && backgroundTask.CanRetry())
                {
                    var delay = backgroundTask.ScheduleRetry(ex.ToString());
                    backgroundTask.AssignHangfireJob(_backgroundJobExternal.Schedule<BackgroundTaskJob>(job => job.ExecuteAsync(taskId), handler.Queue, delay));
                }
                else
                {
                    var errorMessage = ex is UserFriendlyException ? ex.Message
                        : isTransient ? TransientErrorMessages.RetryExhausted
                        : BackgroundTaskConst.FAILED_MESSAGE;
                    backgroundTask.Fail(errorMessage, ex.ToString(), GetVietnamTime());
                }
            }
            await SaveAndNotifyAsync();

            // Đã chốt thì báo người tạo và thành viên cặp theo vai trò handler khai, Type theo handler; lỗi thì mọi Admin nhận thêm dòng có BackgroundTaskId.
            // Kind không còn handler thì không biết Type nên không báo
            if (handler != null && backgroundTask.IsFinished())
            {
                await NotifyRunningChangedAsync(handler, false);
                var isSucceeded = backgroundTask.Status == BackgroundTaskConst.STATUS_SUCCEEDED;
                await _notificationService.NotifyAsync(new NotifyRequestDto
                {
                    Type = isSucceeded ? handler.SucceededNotificationType : handler.FailedNotificationType,
                    ProjectId = backgroundTask.ProjectId,
                    DocumentTypeId = backgroundTask.DocumentTypeId,
                    BackgroundTaskId = backgroundTask.Id,
                    UserIds = [backgroundTask.CreatedByUserId],
                    MemberRoles = handler.NotifiedMemberRoles,
                    IncludeAdmins = !isSucceeded,
                    ActorUserId = backgroundTask.CreatedByUserId,
                    ErrorMessage = backgroundTask.ErrorMessage,
                });
            }
        }

        // Ghi tiến độ và nhịp sống tối đa 1 lần / giây; lần báo dày hơn chỉ giữ giá trị mới nhất trên tác vụ để lần ghi sau mang theo
        public async Task ReportAsync(int percent, string? text)
        {
            var now = GetVietnamTime();
            _backgroundTask!.ReportProgress(percent, text, now);
            if (_lastSavedDate != null && now - _lastSavedDate < TimeSpan.FromMilliseconds(BackgroundTaskConst.PROGRESS_SAVE_INTERVAL_MILLISECONDS))
            {
                return;
            }
            await SaveAndNotifyAsync();
        }

        // Báo handler tác vụ bắt đầu chạy / đã chốt; lỗi chỉ ghi log, không làm hỏng tác vụ
        private async Task NotifyRunningChangedAsync(IBackgroundTaskHandler handler, bool isRunning)
        {
            try
            {
                await handler.OnRunningChangedAsync(_backgroundTask!, isRunning);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(NotifyRunningChangedAsync)}, taskId={_backgroundTask!.Id}, isRunning={isRunning}");
            }
        }

        // Lưu trạng thái tác vụ rồi đẩy BackgroundTaskUpdated; lỗi đẩy SignalR chỉ ghi log, không làm hỏng tác vụ
        private async Task SaveAndNotifyAsync()
        {
            await _unitOfWork.SaveChangesAsync();
            _lastSavedDate = GetVietnamTime();

            var payload = new ViewBackgroundTaskUpdatedDto
            {
                Id = _backgroundTask!.Id,
                Kind = _backgroundTask.Kind,
                Status = _backgroundTask.Status,
                Progress = _backgroundTask.Progress,
                ProgressText = _backgroundTask.ProgressText,
                ProjectId = _backgroundTask.ProjectId,
                DocumentTypeId = _backgroundTask.DocumentTypeId,
            };
            try
            {
                foreach (var userId in _recipientUserIds)
                {
                    await _signalRExternal.SendToUserAsync(userId, SignalRConst.EVENT_BACKGROUND_TASK_UPDATED, payload);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(SaveAndNotifyAsync)}, taskId={_backgroundTask.Id}");
            }
        }
    }
}
