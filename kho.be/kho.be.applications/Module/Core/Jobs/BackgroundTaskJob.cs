using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.BackgroundJob;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Core.Jobs
{
    // Job Hangfire chung của mọi tác vụ nền, tham số chỉ taskId. Job tự bắt mọi lỗi và ghi vào BackgroundTask nên Hangfire không tự thử lại.
    // Job cũng là IBackgroundTaskProgress của lần chạy: mỗi lần chạy một instance riêng (scope Hangfire) nên giữ được trạng thái lần chạy
    public class BackgroundTaskJob : BaseService, IBackgroundTaskProgress
    {
        private readonly IBackgroundJobExternal _backgroundJobExternal;
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private BackgroundTask? _backgroundTask;
        private List<string> _recipientUserIds = [];
        private DateTime? _lastSavedDate;

        public BackgroundTaskJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<BackgroundTaskJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IBackgroundJobExternal backgroundJobExternal, IServiceScopeFactory serviceScopeFactory, IBackgroundTaskService backgroundTaskService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _backgroundJobExternal = backgroundJobExternal;
            _serviceScopeFactory = serviceScopeFactory;
            _backgroundTaskService = backgroundTaskService;
        }

        // Chạy handler theo Kind rồi ghi kết quả; lỗi tạm thời còn lượt thì hẹn chạy lại, lỗi khác hoặc hết lượt thì chốt Lỗi
        public async Task ExecuteAsync(int taskId)
        {
            _logger.LogInformation($"{nameof(ExecuteAsync)} taskId={taskId}");
            var backgroundTask = _khoDbContext.BackgroundTasks.FirstOrDefault(t => t.Id == taskId);
            // Tác vụ đã bị dọn hoặc đã chốt (watchdog chuyển Lỗi) thì bỏ lần chạy này
            if (backgroundTask == null || backgroundTask.Status is BackgroundTaskConst.STATUS_SUCCEEDED or BackgroundTaskConst.STATUS_FAILED)
            {
                return;
            }
            _recipientUserIds = _backgroundTaskService.GetUpdatedRecipientUserIds(backgroundTask);
            _backgroundTask = backgroundTask;
            _backgroundTaskService.Start(backgroundTask, GetVietnamTime());
            await SaveAndNotifyAsync();

            // Handler chạy trong scope riêng: lỗi giữa chừng không để lại thay đổi dở trên DbContext dùng để ghi trạng thái tác vụ
            await using var handlerScope = _serviceScopeFactory.CreateAsyncScope();
            IBackgroundTaskHandler? handler = null;
            try
            {
                handler = handlerScope.ServiceProvider.GetRequiredKeyedService<IBackgroundTaskHandler>(backgroundTask.Kind);
                var result = await handler.ExecuteAsync(backgroundTask, this);
                // Handler đã chốt Thành công trong transaction của nó (DbContext khác): đọc lại để không ghi đè, bỏ tiến độ chưa lưu
                if (handler.SucceedsInOwnTransaction)
                {
                    _khoDbContext.Entry(backgroundTask).Reload();
                }
                else
                {
                    _backgroundTaskService.Succeed(backgroundTask, result != null ? JsonSerializer.Serialize(result) : null, GetVietnamTime());
                }
            }
            catch (UserFriendlyException ex) when (ex.ErrorCode == ErrorCodes.CoreErrorBackgroundTaskClosed)
            {
                // Watchdog đã chốt Lỗi và đã báo trong lúc lần chạy này còn sống; giữ trạng thái watchdog ghi, không báo lần hai
                _logger.LogWarning($"{nameof(ExecuteAsync)} taskId={taskId}, kind={backgroundTask.Kind}, closed by watchdog");
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(ExecuteAsync)} taskId={taskId}, kind={backgroundTask.Kind}, attempt={backgroundTask.Attempt}");
                var isTransient = TransientErrorCodes.IsTransient(ex);
                if (handler != null && isTransient && backgroundTask.Attempt < backgroundTask.MaxAttempts)
                {
                    var delay = _backgroundTaskService.ScheduleRetry(backgroundTask, ex.ToString());
                    backgroundTask.HangfireJobId = _backgroundJobExternal.Schedule<BackgroundTaskJob>(job => job.ExecuteAsync(taskId), handler.Queue, delay);
                }
                else
                {
                    var errorMessage = ex is UserFriendlyException ? ex.Message
                        : isTransient ? TransientErrorMessages.RetryExhausted
                        : BackgroundTaskConst.FAILED_MESSAGE;
                    _backgroundTaskService.Fail(backgroundTask, errorMessage, ex.ToString(), GetVietnamTime());
                }
            }
            await SaveAndNotifyAsync();
            // Kind không còn handler thì không biết Type nên không báo
            if (handler != null && backgroundTask.Status is BackgroundTaskConst.STATUS_SUCCEEDED or BackgroundTaskConst.STATUS_FAILED)
            {
                await _backgroundTaskService.NotifyFinishedAsync(backgroundTask, handler);
            }
        }

        // Ghi tiến độ và nhịp sống tối đa 1 lần / giây; lần báo dày hơn chỉ giữ giá trị mới nhất trên tác vụ để lần ghi sau mang theo
        public async Task ReportAsync(int percent, string? text)
        {
            var now = GetVietnamTime();
            _backgroundTaskService.ReportProgress(_backgroundTask!, percent, text, now);
            if (_lastSavedDate != null && now - _lastSavedDate < TimeSpan.FromMilliseconds(BackgroundTaskConst.PROGRESS_SAVE_INTERVAL_MILLISECONDS))
            {
                return;
            }
            await SaveAndNotifyAsync();
        }

        // Lưu trạng thái tác vụ rồi đẩy BackgroundTaskUpdated
        private async Task SaveAndNotifyAsync()
        {
            _khoDbContext.SaveChanges();
            _lastSavedDate = GetVietnamTime();
            await _backgroundTaskService.SendUpdatedAsync(_backgroundTask!, _recipientUserIds);
        }
    }
}
