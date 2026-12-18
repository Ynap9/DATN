using kho.be.applications.Module.Archive.Dtos.ArchiveImport;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Jobs
{
    public class ArchiveAipBuildBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly IArchiveAipService _archiveAipService;

        public ArchiveAipBuildBackgroundTaskHandler(IArchiveAipService archiveAipService)
        {
            _archiveAipService = archiveAipService;
        }

        public string Queue => BackgroundJobConst.QUEUE_DEFAULT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Dựng lại gói AIP của một hồ sơ (cập nhật sau khi sửa đặc tả, hồ sơ trùng được tiếp nhận)
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var dossierId = JsonSerializer.Deserialize<ArchiveAipTaskParametersDto>(backgroundTask.ParametersJson)!.DossierId;
            var objectKey = await _archiveAipService.BuildAsync(dossierId, backgroundTask.CreatedByUserId);
            return new { DossierId = dossierId, ObjectKey = objectKey };
        }
    }
}
