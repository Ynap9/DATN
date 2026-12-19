using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Package;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Submission;
using System.Text.Json;

namespace kho.be.applications.Module.Submission.Jobs
{
    public class SubmissionPackageCheckHandler : IBackgroundTaskHandler
    {
        private readonly ISubmissionPackageService _submissionPackageService;

        public SubmissionPackageCheckHandler(ISubmissionPackageService submissionPackageService)
        {
            _submissionPackageService = submissionPackageService;
        }

        // Cùng queue với nạp gói vì cũng đọc / tách tệp lớn và kiểm chữ ký số chạy lâu
        public string Queue => BackgroundJobConst.QUEUE_IMPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;
        // Mỗi gói tự chốt trong transaction riêng; tác vụ chốt Thành công sau cùng như thường
        public bool SucceedsInOwnTransaction => false;

        // Kiểm các gói của một lượt tải rồi đối chiếu mục lục
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var parameters = JsonSerializer.Deserialize<SubmissionPackageCheckParametersDto>(backgroundTask.ParametersJson)!;
            return await _submissionPackageService.CheckPackageFromJob(parameters, backgroundTask.CreatedByUserId, progress);
        }

        // Tác vụ chốt Lỗi (kể cả watchdog) thì gói còn Đang kiểm chốt Lỗi
        public Task OnFinishedAsync(BackgroundTask backgroundTask)
        {
            if (backgroundTask.Status == BackgroundTaskConst.STATUS_FAILED)
            {
                var parameters = JsonSerializer.Deserialize<SubmissionPackageCheckParametersDto>(backgroundTask.ParametersJson)!;
                _submissionPackageService.FailInterrupted(parameters, backgroundTask.ErrorMessage ?? SubmissionConst.PACKAGE_INTERRUPTED);
            }
            return Task.CompletedTask;
        }
    }
}
