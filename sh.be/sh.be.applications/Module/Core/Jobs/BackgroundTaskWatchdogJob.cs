using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.BackgroundJob;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.Error;

namespace sh.be.applications.Module.Core.Jobs
{
    public class BackgroundTaskWatchdogJob : BaseService
    {
        private readonly IBackgroundTaskRepository _backgroundTaskRepository;
        private readonly IBackgroundJobExternal _backgroundJobExternal;
        private readonly IServiceProvider _serviceProvider;
        private readonly IBackgroundTaskService _backgroundTaskService;

        public BackgroundTaskWatchdogJob(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<BackgroundTaskWatchdogJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IBackgroundTaskRepository backgroundTaskRepository, IBackgroundJobExternal backgroundJobExternal, IServiceProvider serviceProvider,
            IBackgroundTaskService backgroundTaskService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _backgroundTaskRepository = backgroundTaskRepository;
            _backgroundJobExternal = backgroundJobExternal;
            _serviceProvider = serviceProvider;
            _backgroundTaskService = backgroundTaskService;
        }

        // Chốt Lỗi tác vụ Đang chạy mất nhịp sống quá hạn và tác vụ Chờ quá lâu mà không có server nghe queue; cả hai nhả khoá độc quyền.
        // Lưu xong thì báo như job tự chốt
        public async Task ExecuteAsync()
        {
            var now = GetVietnamTime();
            _logger.LogInformation($"{nameof(ExecuteAsync)}, now={now:yyyyMMddHHmm}");
            var failedTasks = new List<BackgroundTask>();
            foreach (var backgroundTask in await _backgroundTaskRepository.GetRunningWithoutHeartbeatSinceAsync(now.AddMinutes(-BackgroundTaskConst.HEARTBEAT_TIMEOUT_MINUTES)))
            {
                backgroundTask.Fail(BackgroundTaskConst.INTERRUPTED_MESSAGE, null, now);
                failedTasks.Add(backgroundTask);
            }
            foreach (var backgroundTask in await _backgroundTaskRepository.GetWaitingCreatedBeforeAsync(now.AddMinutes(-BackgroundTaskConst.WAITING_TIMEOUT_MINUTES)))
            {
                // Kind không còn handler (bản chạy không đăng ký Kind đó) cũng không có server nào chạy được
                var handler = _serviceProvider.GetKeyedService<IBackgroundTaskHandler>(backgroundTask.Kind);
                if (handler == null || !_backgroundJobExternal.HasServerForQueue(handler.Queue))
                {
                    backgroundTask.Fail(ErrorMessages.GetMessage(ErrorCodes.CoreErrorBackgroundJobUnavailable), null, now);
                    failedTasks.Add(backgroundTask);
                }
            }
            await _unitOfWork.SaveChangesAsync();

            foreach (var backgroundTask in failedTasks)
            {
                await NotifyFailedAsync(backgroundTask);
            }
        }

        // Đẩy BackgroundTaskUpdated, rồi báo handler và gửi thông báo Lỗi khi Kind còn handler; lỗi chỉ ghi log để tác vụ sau vẫn được báo
        private async Task NotifyFailedAsync(BackgroundTask backgroundTask)
        {
            try
            {
                await _backgroundTaskService.SendUpdatedAsync(backgroundTask, await _backgroundTaskService.GetUpdatedRecipientUserIdsAsync(backgroundTask));
                var handler = _serviceProvider.GetKeyedService<IBackgroundTaskHandler>(backgroundTask.Kind);
                if (handler != null)
                {
                    await _backgroundTaskService.NotifyFinishedAsync(backgroundTask, handler);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(NotifyFailedAsync)}, taskId={backgroundTask.Id}, kind={backgroundTask.Kind}");
            }
        }
    }
}
