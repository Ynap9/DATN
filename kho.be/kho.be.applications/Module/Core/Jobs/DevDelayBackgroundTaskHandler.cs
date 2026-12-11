using kho.be.applications.Module.Core.Dtos.BackgroundTask;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using System.Net;
using System.Text.Json;

namespace kho.be.applications.Module.Core.Jobs
{
    // Kind kiểm thử DEV_DELAY, chỉ đăng ký khi chạy Development
    public class DevDelayBackgroundTaskHandler : IBackgroundTaskHandler
    {
        public string Queue => BackgroundJobConst.QUEUE_DEFAULT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // FailTimes lần chạy đầu ném lỗi tạm thời (HTTP 503) để thử cơ chế thử lại; lần sau chạy Seconds giây, báo tiến độ mỗi giây
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var parameters = JsonSerializer.Deserialize<DevDelayParametersDto>(backgroundTask.ParametersJson)!;
            if (backgroundTask.Attempt < parameters.FailTimes)
            {
                throw new HttpRequestException(String.Format(BackgroundTaskConst.DEV_DELAY_FAIL_MESSAGE, backgroundTask.Attempt + 1), null, HttpStatusCode.ServiceUnavailable);
            }
            for (var second = 1; second <= parameters.Seconds; second++)
            {
                await Task.Delay(TimeSpan.FromSeconds(1));
                await progress.ReportAsync(second * 100 / parameters.Seconds, String.Format(BackgroundTaskConst.DEV_DELAY_PROGRESS_FORMAT, second, parameters.Seconds));
            }
            return parameters;
        }
    }
}
