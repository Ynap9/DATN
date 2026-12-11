using sh.be.applications.Module.Construction.Interfaces.Services;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Module.Core.Entities;
using sh.be.shared.Constants.BackgroundJob;
using sh.be.shared.Constants.Core;

namespace sh.be.applications.Module.Construction.Jobs
{
    // Kind PROJECT_STORAGE_RELEASE: xoá PDF gốc của văn bản đã ký ở dự án Đã xong rồi chuyển dự án Lưu trữ; lỗi tạm thì khung thử lại,
    // chạy lại làm tiếp phần còn lại (link đã đánh dấu bị bỏ)
    public class ProjectStorageReleaseBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly IProjectStorageReleaseService _projectStorageReleaseService;

        public ProjectStorageReleaseBackgroundTaskHandler(IProjectStorageReleaseService projectStorageReleaseService)
        {
            _projectStorageReleaseService = projectStorageReleaseService;
        }

        public string Queue => BackgroundJobConst.QUEUE_DEFAULT;
        public string SucceededNotificationType => NotificationConst.TYPE_PROJECT_STORAGE_RELEASE_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_PROJECT_STORAGE_RELEASE_FAILED;

        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            return await _projectStorageReleaseService.RunFromJob(backgroundTask, progress);
        }
    }
}
