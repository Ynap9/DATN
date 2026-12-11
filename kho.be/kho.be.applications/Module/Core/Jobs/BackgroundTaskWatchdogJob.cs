using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.BackgroundJob;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.Error;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Core.Jobs
{
    public class BackgroundTaskWatchdogJob : BaseService
    {
        private readonly IBackgroundJobExternal _backgroundJobExternal;
        private readonly IServiceProvider _serviceProvider;
        private readonly IBackgroundTaskService _backgroundTaskService;

        public BackgroundTaskWatchdogJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<BackgroundTaskWatchdogJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IBackgroundJobExternal backgroundJobExternal, IServiceProvider serviceProvider, IBackgroundTaskService backgroundTaskService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _backgroundJobExternal = backgroundJobExternal;
            _serviceProvider = serviceProvider;
            _backgroundTaskService = backgroundTaskService;
        }

        // Chốt Lỗi tác vụ Đang chạy mất nhịp sống quá hạn và tác vụ Chờ quá lâu mà không có server nghe queue; cả hai nhả khoá độc quyền.
        // Lưu xong thì báo như job tự chốt
        public async Task ExecuteAsync()
        {
            var now = GetVietnamTime();
            _logger.LogInformation($"{nameof(ExecuteAsync)} now={now:yyyyMMddHHmm}");
            var heartbeatBefore = now.AddMinutes(-BackgroundTaskConst.HEARTBEAT_TIMEOUT_MINUTES);
            var waitingBefore = now.AddMinutes(-BackgroundTaskConst.WAITING_TIMEOUT_MINUTES);
            var failedTasks = new List<BackgroundTask>();

            var lostTasks = _khoDbContext.BackgroundTasks
                .Where(t => t.Status == BackgroundTaskConst.STATUS_RUNNING && (t.HeartbeatDate ?? t.StartedDate ?? t.CreatedDate) < heartbeatBefore)
                .ToList();
            foreach (var backgroundTask in lostTasks)
            {
                _backgroundTaskService.Fail(backgroundTask, BackgroundTaskConst.INTERRUPTED_MESSAGE, null, now);
                failedTasks.Add(backgroundTask);
            }

            var waitingTasks = _khoDbContext.BackgroundTasks
                .Where(t => t.Status == BackgroundTaskConst.STATUS_WAITING && t.CreatedDate < waitingBefore)
                .ToList();
            foreach (var backgroundTask in waitingTasks)
            {
                // Kind không còn handler (bản chạy không đăng ký Kind đó) cũng không có server nào chạy được
                var handler = _serviceProvider.GetKeyedService<IBackgroundTaskHandler>(backgroundTask.Kind);
                if (handler == null || !_backgroundJobExternal.HasServerForQueue(handler.Queue))
                {
                    _backgroundTaskService.Fail(backgroundTask, ErrorMessages.GetMessage(ErrorCodes.CoreErrorBackgroundJobUnavailable), null, now);
                    failedTasks.Add(backgroundTask);
                }
            }
            _khoDbContext.SaveChanges();

            foreach (var backgroundTask in failedTasks)
            {
                await NotifyFailedAsync(backgroundTask);
            }
        }

        // Đẩy BackgroundTaskUpdated, rồi gửi thông báo Lỗi khi Kind còn handler; lỗi chỉ ghi log để tác vụ sau vẫn được báo
        private async Task NotifyFailedAsync(BackgroundTask backgroundTask)
        {
            try
            {
                await _backgroundTaskService.SendUpdatedAsync(backgroundTask, _backgroundTaskService.GetUpdatedRecipientUserIds(backgroundTask));
                var handler = _serviceProvider.GetKeyedService<IBackgroundTaskHandler>(backgroundTask.Kind);
                if (handler != null)
                {
                    await _backgroundTaskService.NotifyFinishedAsync(backgroundTask, handler);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(NotifyFailedAsync)} taskId={backgroundTask.Id}, kind={backgroundTask.Kind}");
            }
        }
    }
}
