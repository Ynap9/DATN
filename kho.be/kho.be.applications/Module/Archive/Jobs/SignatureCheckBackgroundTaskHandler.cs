using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;

namespace kho.be.applications.Module.Archive.Jobs
{
    public class SignatureCheckBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly ISignatureCheckService _signatureCheckService;

        public SignatureCheckBackgroundTaskHandler(ISignatureCheckService signatureCheckService)
        {
            _signatureCheckService = signatureCheckService;
        }

        // Tải và kiểm mọi văn bản PDF đang lưu, chạy lâu: không dùng queue import (1 worker) để khỏi chặn nạp gói
        public string Queue => BackgroundJobConst.QUEUE_EXPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Một lượt kiểm chữ ký số
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            return await _signatureCheckService.RunFromTask(backgroundTask.Id, progress);
        }
    }
}
