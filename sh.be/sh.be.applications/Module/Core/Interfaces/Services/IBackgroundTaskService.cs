using sh.be.applications.Module.Core.Dtos.BackgroundTask;
using sh.be.domain.Module.Core.Entities;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Core.Interfaces.Services
{
    public interface IBackgroundTaskService
    {
        Task<int> EnqueueAsync(string kind, int? projectId, int? documentTypeId, Guid requestId, object parameters, string? exclusiveKey);
        Task SucceedInTransactionAsync(int backgroundTaskId, object? result);
        Task<BaseResponsePagingDto<ViewBackgroundTaskDto>> FindPaging(FindPagingBackgroundTaskDto dto);
        Task<FindBackgroundTaskByIdDto> FindById(int id);
        Task<int> CreateDevDelayAsync(CreateDevDelayBackgroundTaskDto dto);
        Task<List<string>> GetUpdatedRecipientUserIdsAsync(BackgroundTask backgroundTask);
        Task SendUpdatedAsync(BackgroundTask backgroundTask, IReadOnlyCollection<string> recipientUserIds);
        Task NotifyRunningChangedAsync(BackgroundTask backgroundTask, IBackgroundTaskHandler handler, bool isRunning);
        Task NotifyFinishedAsync(BackgroundTask backgroundTask, IBackgroundTaskHandler handler);
    }
}
