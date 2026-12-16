using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Packaging.Dtos.PackageBuild;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Packaging.Jobs
{
    // Kind PACKAGE_BUILD: dựng gói TT05 cho các gói không lỗi của một phiên đã kiểm
    public class PackageBuildBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly IPackageBuildService _packageBuildService;
        private readonly ILogger<PackageBuildBackgroundTaskHandler> _logger;

        public PackageBuildBackgroundTaskHandler(IPackageBuildService packageBuildService, ILogger<PackageBuildBackgroundTaskHandler> logger)
        {
            _packageBuildService = packageBuildService;
            _logger = logger;
        }

        public string Queue => BackgroundJobConst.QUEUE_DEFAULT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Dựng gói rồi đổi trạng thái dựng thành kết quả tác vụ: done là Thành công (kèm số gói lỗi), failed là Lỗi
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var sessionId = JsonSerializer.Deserialize<PackageSessionTaskParametersDto>(backgroundTask.ParametersJson)!.SessionId;
            PackageBuildProgressDto session;
            int builtPackageCount;
            try
            {
                await _packageBuildService.BuildFromJob(sessionId, backgroundTask.CreatedByUserId, progress);
                session = _packageBuildService.GetBuildProgress(sessionId);
                builtPackageCount = _packageBuildService.GetPackages(sessionId).Count;
            }
            // Không để khung thử lại lỗi tạm: dựng lại giữa chừng tải lên ZIP mới cho cả gói đã dựng xong
            catch (Exception ex) when (ex is not UserFriendlyException || TransientErrorCodes.IsTransient(ex))
            {
                _logger.LogError(ex, $"{nameof(ExecuteAsync)} sessionId={sessionId}");
                throw new UserFriendlyException(ErrorCodes.InternalServerError, ex is UserFriendlyException ? ex.Message : PackageBuildConst.BUILD_FAILED_MESSAGE);
            }

            if (session.BuildStatus != PackageBuildConst.DONE)
            {
                throw new UserFriendlyException(ErrorCodes.InternalServerError, session.BuildFailReason ?? PackageBuildConst.BUILD_FAILED_MESSAGE);
            }
            return new
            {
                SessionId = sessionId,
                session.BuildTotal,
                session.BuildDone,
                FailedPackages = session.BuildTotal - builtPackageCount,
            };
        }

        // Tác vụ đã chốt (kể cả watchdog chốt Lỗi khi mất nhịp sống) mà phiên còn đang dựng thì chốt dựng lỗi, màn không treo "đang dựng"
        public Task OnFinishedAsync(BackgroundTask backgroundTask)
        {
            var sessionId = JsonSerializer.Deserialize<PackageSessionTaskParametersDto>(backgroundTask.ParametersJson)!.SessionId;
            _packageBuildService.FailInterruptedBuild(sessionId, backgroundTask.ErrorMessage ?? BackgroundTaskConst.INTERRUPTED_MESSAGE);
            return Task.CompletedTask;
        }
    }
}
