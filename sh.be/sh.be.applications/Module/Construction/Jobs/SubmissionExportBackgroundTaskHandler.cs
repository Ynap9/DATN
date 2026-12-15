using sh.be.applications.Module.Construction.Dtos.Submission;
using sh.be.applications.Module.Construction.Interfaces.Services;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Module.Core.Entities;
using sh.be.shared.Constants.BackgroundJob;
using sh.be.shared.Constants.Core;
using System.Text.Json;

namespace sh.be.applications.Module.Construction.Jobs
{
    // Kind SUBMISSION_EXPORT_EXCEL / SUBMISSION_EXPORT_SHEET: xuất văn bản theo bộ lọc của tác vụ, quyền kiểm lại theo người tạo tác vụ
    public class SubmissionExportBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly ISubmissionService _submissionService;

        public SubmissionExportBackgroundTaskHandler(ISubmissionService submissionService)
        {
            _submissionService = submissionService;
        }

        public string Queue => BackgroundJobConst.QUEUE_EXPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_EXPORT_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_EXPORT_FAILED;

        // Excel trả khoá file để GET trạng thái sinh link tải; Sheet không có kết quả
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var parameters = JsonSerializer.Deserialize<SubmissionExportParametersDto>(backgroundTask.ParametersJson)!;
            var userId = backgroundTask.CreatedByUserId;
            switch (backgroundTask.Kind)
            {
                case BackgroundTaskConst.KIND_SUBMISSION_EXPORT_EXCEL:
                    return await _submissionService.ExportExcelFromJob(parameters.Request.Deserialize<ExportSubmissionDto>()!, userId, parameters.RestrictedUserId,
                        parameters.ObjectKey!, progress);
                case BackgroundTaskConst.KIND_SUBMISSION_EXPORT_SHEET:
                    await _submissionService.ExportSheetFromJob(parameters.Request.Deserialize<ExportSheetSubmissionDto>()!, userId, parameters.RestrictedUserId, progress);
                    return null;
                default:
                    throw new InvalidOperationException($"Xuất không hỗ trợ Kind={backgroundTask.Kind}");
            }
        }
    }
}
