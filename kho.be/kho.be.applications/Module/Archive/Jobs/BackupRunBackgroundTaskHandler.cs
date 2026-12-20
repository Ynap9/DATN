using kho.be.applications.Module.Archive.Dtos.Backup;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Jobs
{
    public class BackupRunBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly IBackupService _backupService;

        public BackupRunBackgroundTaskHandler(IBackupService backupService)
        {
            _backupService = backupService;
        }

        // Lượt chờ các tác vụ khác chạy xong: không dùng queue import (1 worker) để khỏi chờ chính tác vụ đang xếp sau nó
        public string Queue => BackgroundJobConst.QUEUE_EXPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Chạy lượt sao lưu "Sao lưu ngay"
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var runId = JsonSerializer.Deserialize<BackupRunParametersDto>(backgroundTask.ParametersJson)!.RunId;
            return await _backupService.RunFromJob(runId, progress);
        }

        // Tác vụ chốt Lỗi (kể cả watchdog) mà lượt còn Đang chạy thì chốt lượt Lỗi để nhả khoá ghi
        public Task OnFinishedAsync(BackgroundTask backgroundTask)
        {
            if (backgroundTask.Status == BackgroundTaskConst.STATUS_FAILED)
            {
                var runId = JsonSerializer.Deserialize<BackupRunParametersDto>(backgroundTask.ParametersJson)!.RunId;
                _backupService.FailInterrupted(runId, backgroundTask.ErrorMessage);
            }
            return Task.CompletedTask;
        }
    }
}
