using kho.be.applications.Module.Archive.Dtos.Backup;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Jobs
{
    public class BackupRestoreBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly IBackupIncidentService _backupIncidentService;

        public BackupRestoreBackgroundTaskHandler(IBackupIncidentService backupIncidentService)
        {
            _backupIncidentService = backupIncidentService;
        }

        public string Queue => BackgroundJobConst.QUEUE_EXPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Phục hồi tệp của sự cố từ bộ sao lưu thứ hai
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var parameters = JsonSerializer.Deserialize<BackupRestoreParametersDto>(backgroundTask.ParametersJson)!;
            return await _backupIncidentService.RestoreFromJob(parameters, backgroundTask.CreatedByUserId, progress);
        }

        // Tác vụ chốt Lỗi (kể cả watchdog) mà sự cố còn Đang phục hồi thì chốt sự cố Lỗi
        public Task OnFinishedAsync(BackgroundTask backgroundTask)
        {
            if (backgroundTask.Status == BackgroundTaskConst.STATUS_FAILED)
            {
                var incidentId = JsonSerializer.Deserialize<BackupRestoreParametersDto>(backgroundTask.ParametersJson)!.IncidentId;
                _backupIncidentService.FailInterrupted(incidentId);
            }
            return Task.CompletedTask;
        }
    }
}
