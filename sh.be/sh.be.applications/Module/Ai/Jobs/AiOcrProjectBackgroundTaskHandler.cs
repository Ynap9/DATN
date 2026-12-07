using sh.be.applications.Module.Ai.Interfaces.Services;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Module.Core.Entities;
using sh.be.shared.Constants.BackgroundJob;
using sh.be.shared.Constants.Core;

namespace sh.be.applications.Module.Ai.Jobs
{
    // Kind AI_OCR_PROJECT: OCR mọi văn bản của dự án theo cấu hình AI từng loại tài liệu, ghi kết quả vào dữ liệu văn bản.
    // Queue riêng vì một tác vụ chạy hàng giờ, không được giữ worker của import / xuất / job định kỳ
    public class AiOcrProjectBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly IAiOcrService _aiOcrService;

        public AiOcrProjectBackgroundTaskHandler(IAiOcrService aiOcrService)
        {
            _aiOcrService = aiOcrService;
        }

        public string Queue => BackgroundJobConst.QUEUE_AI_OCR;
        public string SucceededNotificationType => NotificationConst.TYPE_AI_OCR_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_AI_OCR_FAILED;

        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            return await _aiOcrService.RunProjectFromJob(backgroundTask, progress);
        }
    }
}
