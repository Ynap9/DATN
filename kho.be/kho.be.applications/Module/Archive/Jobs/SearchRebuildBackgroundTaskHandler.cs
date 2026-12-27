using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;

namespace kho.be.applications.Module.Archive.Jobs
{
    public class SearchRebuildBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly ISearchIndexService _searchIndexService;

        public SearchRebuildBackgroundTaskHandler(ISearchIndexService searchIndexService)
        {
            _searchIndexService = searchIndexService;
        }

        // Nạp lại cả kho chạy lâu: không dùng queue import (1 worker) để khỏi chặn nạp gói
        public string Queue => BackgroundJobConst.QUEUE_EXPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Dựng lại toàn bộ chỉ mục tìm kiếm
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            return await _searchIndexService.RebuildFromJobAsync(progress);
        }
    }
}
