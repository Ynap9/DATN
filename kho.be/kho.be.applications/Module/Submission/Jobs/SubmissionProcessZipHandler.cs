using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Dossier;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using System.Text.Json;

namespace kho.be.applications.Module.Submission.Jobs
{
    // Kind SUBMISSION_PROCESS_ZIP: nén hồ sơ quá trình thu nộp của một đăng ký Hoàn thành
    public class SubmissionProcessZipHandler : IBackgroundTaskHandler
    {
        private readonly ISubmissionDossierService _dossierService;

        public SubmissionProcessZipHandler(ISubmissionDossierService dossierService)
        {
            _dossierService = dossierService;
        }

        public string Queue => BackgroundJobConst.QUEUE_EXPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Dựng mục lục, nén tệp rồi đưa lên kho file
        public Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var parameters = JsonSerializer.Deserialize<SubmissionProcessZipParametersDto>(backgroundTask.ParametersJson)!;
            return _dossierService.BuildProcessZipFromJob(parameters, progress);
        }
    }
}
