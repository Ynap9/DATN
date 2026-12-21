using kho.be.applications.Module.Archive.Dtos.SignatureCheck;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Jobs
{
    public class ArchiveTimestampBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly ISignatureCheckService _signatureCheckService;

        public ArchiveTimestampBackgroundTaskHandler(ISignatureCheckService signatureCheckService)
        {
            _signatureCheckService = signatureCheckService;
        }

        public string Queue => BackgroundJobConst.QUEUE_EXPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Gia hạn dấu thời gian lưu trữ cho các văn bản đã chọn ở màn Kiểm chữ ký định kỳ
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var documentIds = JsonSerializer.Deserialize<ArchiveTimestampTaskParametersDto>(backgroundTask.ParametersJson)!.DocumentIds;
            return await _signatureCheckService.RunArchiveTimestampFromTask(backgroundTask.Id, documentIds, backgroundTask.CreatedByUserId, progress);
        }
    }
}
