using Microsoft.Extensions.Logging;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.applications.Module.Packaging.Dtos.PackageSession;
using sh.be.applications.Module.Packaging.Interfaces.Services;
using sh.be.domain.Module.Core.Entities;
using sh.be.shared.Constants.BackgroundJob;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.Packaging;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Packaging.Jobs
{
    // Kind PACKAGE_VERIFY: kiểm một phiên đóng gói; kết quả tác vụ lấy theo trạng thái phiên sau khi kiểm xong
    public class PackageVerifyBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly IPackageSessionService _packageSessionService;
        private readonly ILogger<PackageVerifyBackgroundTaskHandler> _logger;

        public PackageVerifyBackgroundTaskHandler(IPackageSessionService packageSessionService, ILogger<PackageVerifyBackgroundTaskHandler> logger)
        {
            _packageSessionService = packageSessionService;
            _logger = logger;
        }

        public string Queue => BackgroundJobConst.QUEUE_DEFAULT;
        public string SucceededNotificationType => NotificationConst.TYPE_PACKAGE_VERIFY_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_PACKAGE_VERIFY_FAILED;

        // Kiểm phiên rồi đổi trạng thái phiên thành kết quả tác vụ: passed / warning là Thành công, failed / cancelled là Lỗi
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var sessionId = JsonSerializer.Deserialize<PackageSessionTaskParametersDto>(backgroundTask.ParametersJson)!.SessionId;
            PackageSessionProgressDto session;
            try
            {
                await _packageSessionService.VerifyFromJob(sessionId, backgroundTask.CreatedByUserId, progress);
                session = await _packageSessionService.GetProgress(sessionId);
            }
            // Không để khung thử lại lỗi tạm: hồ sơ của phiên được thêm trước các lô nên kiểm lại cùng phiên sinh hồ sơ trùng
            catch (Exception ex) when (ex is not UserFriendlyException || TransientErrorCodes.IsTransient(ex))
            {
                _logger.LogError(ex, $"{nameof(ExecuteAsync)}, sessionId={sessionId}");
                throw new UserFriendlyException(ErrorCodes.InternalServerError, ex is UserFriendlyException ? ex.Message : PackageSessionConst.VERIFY_FAILED_MESSAGE);
            }

            return session.Status switch
            {
                PackageSessionConst.PASSED or PackageSessionConst.WARNING => new
                {
                    SessionId = sessionId,
                    session.Status,
                    session.TotalDocument,
                    session.ErrorDocument,
                    session.WarningDocument,
                },
                PackageSessionConst.CANCELLED => throw new UserFriendlyException(ErrorCodes.InternalServerError, PackageSessionConst.CANCELLED_MESSAGE),
                _ => throw new UserFriendlyException(ErrorCodes.InternalServerError,
                    session.FailReason ?? String.Format(PackageSessionConst.VERIFY_NOT_PASSED_FORMAT, session.ErrorDocument)),
            };
        }

        // Tác vụ đã chốt (kể cả watchdog chốt Lỗi khi mất nhịp sống) mà phiên còn running thì chốt phiên failed, màn không treo "đang kiểm"
        public async Task OnRunningChangedAsync(BackgroundTask backgroundTask, bool isRunning)
        {
            if (isRunning)
            {
                return;
            }
            var sessionId = JsonSerializer.Deserialize<PackageSessionTaskParametersDto>(backgroundTask.ParametersJson)!.SessionId;
            await _packageSessionService.FailInterruptedVerify(sessionId, backgroundTask.ErrorMessage ?? BackgroundTaskConst.INTERRUPTED_MESSAGE);
        }
    }
}
