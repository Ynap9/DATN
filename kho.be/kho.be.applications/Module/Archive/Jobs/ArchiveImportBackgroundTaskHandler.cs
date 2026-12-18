using kho.be.applications.Module.Archive.Dtos.ArchiveImport;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Jobs
{
    public class ArchiveImportBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly IArchiveImportService _archiveImportService;

        public ArchiveImportBackgroundTaskHandler(IArchiveImportService archiveImportService)
        {
            _archiveImportService = archiveImportService;
        }

        // Nạp gói có server riêng (queue import) vì đọc / tách tệp lớn chạy lâu
        public string Queue => BackgroundJobConst.QUEUE_IMPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;
        // Chốt Thành công trong cùng transaction ghi hồ sơ vào kho
        public bool SucceedsInOwnTransaction => true;

        // Đọc / kiểm các ZIP của lần nộp, ghi hồ sơ đạt vào kho rồi dựng AIP
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var accessionId = JsonSerializer.Deserialize<ArchiveImportTaskParametersDto>(backgroundTask.ParametersJson)!.AccessionId;
            return await _archiveImportService.ImportFromJob(accessionId, backgroundTask.Id, backgroundTask.CreatedByUserId, progress);
        }

        // Tác vụ chốt Lỗi (kể cả watchdog) mà lần nộp còn Đang xử lý thì chốt lần nộp Lỗi
        public Task OnFinishedAsync(BackgroundTask backgroundTask)
        {
            if (backgroundTask.Status == BackgroundTaskConst.STATUS_FAILED)
            {
                var accessionId = JsonSerializer.Deserialize<ArchiveImportTaskParametersDto>(backgroundTask.ParametersJson)!.AccessionId;
                _archiveImportService.FailInterrupted(accessionId, backgroundTask.ErrorMessage ?? AccessionConst.INTERRUPTED_MESSAGE);
            }
            return Task.CompletedTask;
        }
    }
}
