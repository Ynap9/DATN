using kho.be.applications.Module.Archive.Dtos.IntegrityCheck;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Jobs
{
    public class IntegrityCheckBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly IIntegrityCheckService _integrityCheckService;

        public IntegrityCheckBackgroundTaskHandler(IIntegrityCheckService integrityCheckService)
        {
            _integrityCheckService = integrityCheckService;
        }

        // Đọc lại toàn bộ tệp của phông chạy hàng giờ: không dùng queue import (1 worker) để khỏi chặn nạp gói
        public string Queue => BackgroundJobConst.QUEUE_EXPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Kiểm toàn vẹn tệp và dữ liệu chủ của một phông
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var runId = JsonSerializer.Deserialize<IntegrityCheckTaskParametersDto>(backgroundTask.ParametersJson)!.RunId;
            return await _integrityCheckService.CheckFromJob(runId, backgroundTask.CreatedByUserId, progress);
        }

        // Tác vụ chốt Lỗi (kể cả watchdog) mà đợt còn Đang kiểm thì chốt đợt Lỗi
        public Task OnFinishedAsync(BackgroundTask backgroundTask)
        {
            if (backgroundTask.Status == BackgroundTaskConst.STATUS_FAILED)
            {
                var runId = JsonSerializer.Deserialize<IntegrityCheckTaskParametersDto>(backgroundTask.ParametersJson)!.RunId;
                _integrityCheckService.FailInterrupted(runId);
            }
            return Task.CompletedTask;
        }
    }
}
