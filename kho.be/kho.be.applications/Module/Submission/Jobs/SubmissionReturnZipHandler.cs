using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Approval;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using System.Text.Json;

namespace kho.be.applications.Module.Submission.Jobs
{
    // Kind SUBMISSION_RETURN_ZIP: nén tệp hồ sơ không đạt của một đăng ký đã duyệt để cơ quan nộp tải về
    public class SubmissionReturnZipHandler : IBackgroundTaskHandler
    {
        private readonly ISubmissionApprovalService _approvalService;

        public SubmissionReturnZipHandler(ISubmissionApprovalService approvalService)
        {
            _approvalService = approvalService;
        }

        public string Queue => BackgroundJobConst.QUEUE_EXPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Nén rồi ghi ReturnObjectKey của đăng ký
        public Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var parameters = JsonSerializer.Deserialize<SubmissionReturnZipParametersDto>(backgroundTask.ParametersJson)!;
            return _approvalService.BuildReturnZipFromJob(parameters, progress);
        }
    }
}
