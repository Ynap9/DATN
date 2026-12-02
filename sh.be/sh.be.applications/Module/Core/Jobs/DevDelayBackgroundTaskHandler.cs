using sh.be.applications.Module.Core.Dtos.BackgroundTask;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Module.Core.Entities;
using sh.be.shared.Constants.BackgroundJob;
using sh.be.shared.Constants.Core;
using System.Net;
using System.Text.Json;

namespace sh.be.applications.Module.Core.Jobs
{
    // Kind kiểm thử DEV_DELAY, chỉ đăng ký khi chạy Development
    public class DevDelayBackgroundTaskHandler : IBackgroundTaskHandler
    {
        public string Queue => BackgroundJobConst.QUEUE_DEFAULT;
        public string SucceededNotificationType => NotificationConst.TYPE_IMPORT_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_IMPORT_FAILED;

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
