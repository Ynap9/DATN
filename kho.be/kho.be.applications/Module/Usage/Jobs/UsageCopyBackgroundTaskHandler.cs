using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Usage.Dtos.UsageCopy;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using System.Text.Json;

namespace kho.be.applications.Module.Usage.Jobs
{
    // Tạo tệp bản cấp (bản sao, PDF chờ ký, tệp xác thực DIP, ZIP DIP); đăng ký cho cả hai Kind cấp bản sao và dựng DIP
    public class UsageCopyBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly IUsageCopyService _usageCopyService;

        public UsageCopyBackgroundTaskHandler(IUsageCopyService usageCopyService)
        {
            _usageCopyService = usageCopyService;
        }

        public string Queue => BackgroundJobConst.QUEUE_DEFAULT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var parameters = JsonSerializer.Deserialize<UsageCopyTaskParametersDto>(backgroundTask.ParametersJson)!;
            await _usageCopyService.ExecuteTask(parameters, backgroundTask.CreatedByUserId, progress);
            return new { parameters.RequestId, parameters.CopyIds };
        }

        public Task OnFinishedAsync(BackgroundTask backgroundTask)
        {
            var parameters = JsonSerializer.Deserialize<UsageCopyTaskParametersDto>(backgroundTask.ParametersJson)!;
            _usageCopyService.FailInterrupted(parameters, backgroundTask.ErrorMessage ?? BackgroundTaskConst.INTERRUPTED_MESSAGE);
            return Task.CompletedTask;
        }
    }
}
