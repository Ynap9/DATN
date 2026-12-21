using kho.be.applications.Module.Core.Dtos.BackgroundTask;
using kho.be.domain.Module.Core.Entities;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Core.Interfaces
{
    public interface IBackgroundTaskService
    {
        int Enqueue(string kind, string? refType, string? refId, Guid requestId, object parameters, string? exclusiveKey, string? createdByUserId = null);
        void SucceedInTransaction(int backgroundTaskId, object? result);
        PagingResult<ViewBackgroundTaskDto> FindPaging(FindPagingBackgroundTaskDto dto);
        FindBackgroundTaskByIdDto FindById(int id);
        int CreateDevDelay(CreateDevDelayBackgroundTaskDto dto);
        List<string> GetUpdatedRecipientUserIds(BackgroundTask backgroundTask);
        Task SendUpdatedAsync(BackgroundTask backgroundTask, IReadOnlyCollection<string> recipientUserIds);
        Task NotifyFinishedAsync(BackgroundTask backgroundTask, IBackgroundTaskHandler handler);
        void Start(BackgroundTask backgroundTask, DateTime startedDate);
        void ReportProgress(BackgroundTask backgroundTask, int percent, string? text, DateTime reportedDate);
        TimeSpan ScheduleRetry(BackgroundTask backgroundTask, string errorDetail);
        void Succeed(BackgroundTask backgroundTask, string? resultJson, DateTime finishedDate);
        void Fail(BackgroundTask backgroundTask, string errorMessage, string? errorDetail, DateTime finishedDate);
    }
}
