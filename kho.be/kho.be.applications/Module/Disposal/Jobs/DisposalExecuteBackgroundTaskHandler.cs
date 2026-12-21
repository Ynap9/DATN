using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Disposal.Dtos.DisposalProposal;
using kho.be.applications.Module.Disposal.Interfaces;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Core;
using System.Text.Json;

namespace kho.be.applications.Module.Disposal.Jobs
{
    public class DisposalExecuteBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly IDisposalExecutionService _disposalExecutionService;

        public DisposalExecuteBackgroundTaskHandler(IDisposalExecutionService disposalExecutionService)
        {
            _disposalExecutionService = disposalExecutionService;
        }

        public string Queue => BackgroundJobConst.QUEUE_EXPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_BACKGROUND_TASK_FAILED;

        // Thực hiện huỷ các dòng Đồng ý của một đề nghị đã có quyết định
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var proposalId = JsonSerializer.Deserialize<DisposalExecuteTaskParametersDto>(backgroundTask.ParametersJson)!.ProposalId;
            return await _disposalExecutionService.RunFromTask(proposalId, backgroundTask.CreatedByUserId, progress);
        }
    }
}
